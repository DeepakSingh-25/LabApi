using FluentValidation;
using Lab.Application.Common.Exceptions;
using Lab.Application.Interfaces.IContext;
using Lab.Application.Interfaces.IRepository;
using Lab.Application.Interfaces.IService;
using Lab.Domain.Common;
using Lab.Domain.Constants;
using Lab.Domain.Entities;
using MediatR;
using System.Net;

namespace Lab.Application.Features.LabTests
{
    // 1. Request — add aur edit dono. Id null = naya test (Id URL se aata hai, body se nahi)
    public record SaveLabTestCommand(
        string Code, string Name, Guid? CategoryId, string SampleType, string? Container,
        decimal? Price, int? TurnaroundHours, string? Preparation, bool IsActive = true)
        : IRequest<ApiResponse<LabTestDto>>
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public Guid? Id { get; init; }
        public string Code { get; init; } = (Code ?? "").Trim().ToUpperInvariant();
        public string Name { get; init; } = (Name ?? "").Trim();
        public string SampleType { get; init; } = (SampleType ?? "").Trim();
        public string? Container { get; init; } = string.IsNullOrWhiteSpace(Container) ? null : Container.Trim();
        public string? Preparation { get; init; } = string.IsNullOrWhiteSpace(Preparation) ? null : Preparation.Trim();
    }

    // 2. Validation
    public class SaveLabTestCommandValidator : AbstractValidator<SaveLabTestCommand>
    {
        public const decimal MaxPrice = 9_999_999.99m;
        public const int MaxTurnaroundHours = 90 * 24;

        public SaveLabTestCommandValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;

            RuleFor(x => x.Code).NotEmpty().WithMessage("Test Code is required")
                .MaximumLength(20).WithMessage("Test Code must be 20 characters or fewer")
                .Matches("^[A-Z0-9-]+$").WithMessage("Test Code can have only letters, numbers and hyphens");

            RuleFor(x => x.Name).NotEmpty().WithMessage("Test Name is required")
                .MaximumLength(150).WithMessage("Test Name must be 150 characters or fewer");

            RuleFor(x => x.CategoryId).NotEmpty().WithMessage("Select a category");

            RuleFor(x => x.SampleType)
                .Must(s => SampleTypes.All.Contains(s, StringComparer.Ordinal)).WithMessage("Select a valid Sample Type");

            RuleFor(x => x.Container).MaximumLength(100).WithMessage("Container must be 100 characters or fewer");

            RuleFor(x => x.Price).NotNull().WithMessage("Price is required")
                .InclusiveBetween(0, MaxPrice).WithMessage("Price must be between 0 and 9999999.99")
                .Must(p => decimal.Round(p!.Value, 2) == p).WithMessage("Price can have at most 2 decimal places");

            RuleFor(x => x.TurnaroundHours)
                .InclusiveBetween(1, MaxTurnaroundHours).WithMessage("Turnaround time must be between 1 hour and 90 days");

            RuleFor(x => x.Preparation)
                .MaximumLength(500).WithMessage("Preparation must be 500 characters or fewer");
        }
    }

    // 3. Handler
    public class SaveLabTestCommandHandler(
        ICurrentUserService currentUser,
        ILabTestRepository tests,
        ITestCategoryRepository categories,
        ITestParameterRepository parameters,
        IUnitOfWork unitOfWork)
        : IRequestHandler<SaveLabTestCommand, ApiResponse<LabTestDto>>
    {
        private const string CodeTaken = "This test code is already in use.";
        private const string NameTaken = "This test name is already in use.";

        public async Task<ApiResponse<LabTestDto>> Handle(SaveLabTestCommand request, CancellationToken cancellationToken)
        {
            if (currentUser.CompanyId is null)
                return Fail("Company not linked. Please contact support.", HttpStatusCode.Conflict);

            LabTest test;
            if (request.Id is { } id)
            {
                var existing = await tests.GetByIdAsync(id, cancellationToken);
                if (existing is null)
                    return Fail("Test not found. It may have been deleted.", HttpStatusCode.NotFound);
                test = existing;
            }
            else
            {
                test = new LabTest();
            }

            // Doosri lab ki category yahan null aati hai. Inactive category sirf tab chalegi jab test pehle se usi mein ho
            var category = await categories.GetByIdAsync(request.CategoryId!.Value, cancellationToken);
            if (category is null || (!category.IsActive && test.CategoryId != category.Id))
                return Fail("This category is not available. Select another one.", HttpStatusCode.BadRequest);

            if (await tests.CodeExistsAsync(request.Code, request.Id, cancellationToken))
                return Fail(CodeTaken, HttpStatusCode.Conflict);
            if (await tests.NameExistsAsync(request.Name, request.Id, cancellationToken))
                return Fail(NameTaken, HttpStatusCode.Conflict);

            test.Code = request.Code;
            test.Name = request.Name;
            test.CategoryId = category.Id;
            test.Category = category;
            test.SampleType = request.SampleType;
            test.Container = request.Container;
            test.Price = request.Price!.Value;
            test.TurnaroundHours = request.TurnaroundHours;
            test.Preparation = request.Preparation;
            test.IsActive = request.IsActive;
            if (request.Id is null)
                await tests.AddAsync(test, cancellationToken);

            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (DuplicateKeyException ex) when (ex.IndexName is DbIndexes.LabTestCode or DbIndexes.LabTestName)
            {
                // Do log ek saath save karein — unique index ne rok diya
                return Fail(ex.IndexName == DbIndexes.LabTestCode ? CodeTaken : NameTaken, HttpStatusCode.Conflict);
            }

            if (request.Id is null)
                return ApiResponse<LabTestDto>.Success(LabTestDto.From(test, 0), "Test added.", HttpStatusCode.Created);

            var parameterCount = await parameters.CountInTestAsync(test.Id, cancellationToken);
            return ApiResponse<LabTestDto>.Success(LabTestDto.From(test, parameterCount), "Test updated.");
        }

        private static ApiResponse<LabTestDto> Fail(string error, HttpStatusCode code) =>
            ApiResponse<LabTestDto>.Fail(error, code);
    }
}
