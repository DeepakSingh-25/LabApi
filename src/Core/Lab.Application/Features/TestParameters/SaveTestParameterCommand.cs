using FluentValidation;
using Lab.Application.Common.Exceptions;
using Lab.Application.Common.Validation;
using Lab.Application.Interfaces.IContext;
using Lab.Application.Interfaces.IRepository;
using Lab.Application.Interfaces.IService;
using Lab.Domain.Common;
using Lab.Domain.Constants;
using Lab.Domain.Entities;
using MediatR;
using System.Net;

namespace Lab.Application.Features.TestParameters
{
    // 1. Request — add aur edit dono. Id null = naya parameter (Id URL se aata hai, body se nahi)
    public record SaveTestParameterCommand(
        Guid? TestId, string Name, string? Unit, decimal? CriticalLow, decimal? CriticalHigh, bool IsActive = true)
        : IRequest<ApiResponse<TestParameterDto>>
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public Guid? Id { get; init; }
        public string Name { get; init; } = (Name ?? "").Trim();
        // Unit ka chhota-bada akshar matlab rakhta hai (mg / Mg), isliye waisa hi rehta hai
        public string? Unit { get; init; } = string.IsNullOrWhiteSpace(Unit) ? null : Unit.Trim();
    }

    // 2. Validation
    public class SaveTestParameterCommandValidator : AbstractValidator<SaveTestParameterCommand>
    {
        public SaveTestParameterCommandValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;

            RuleFor(x => x.TestId).NotEmpty().WithMessage("Select a test");

            RuleFor(x => x.Name).NotEmpty().WithMessage("Parameter Name is required")
                .MaximumLength(100).WithMessage("Parameter Name must be 100 characters or fewer");

            RuleFor(x => x.Unit).MaximumLength(30).WithMessage("Unit must be 30 characters or fewer");

            RuleFor(x => x.CriticalLow).LabValue("Critical Low");
            RuleFor(x => x.CriticalHigh).LabValue("Critical High")
                .Must((x, high) => high is null || x.CriticalLow is null || high > x.CriticalLow)
                .WithMessage("Critical High must be more than Critical Low");
        }
    }

    // 3. Handler
    public class SaveTestParameterCommandHandler(
        ICurrentUserService currentUser,
        ITestParameterRepository parameters,
        ILabTestRepository tests,
        IReferenceRangeRepository ranges,
        IUnitOfWork unitOfWork)
        : IRequestHandler<SaveTestParameterCommand, ApiResponse<TestParameterDto>>
    {
        private const string NameTaken = "This test already has a parameter with this name.";

        public async Task<ApiResponse<TestParameterDto>> Handle(SaveTestParameterCommand request, CancellationToken cancellationToken)
        {
            if (currentUser.CompanyId is null)
                return Fail("Company not linked. Please contact support.", HttpStatusCode.Conflict);

            TestParameter parameter;
            if (request.Id is { } id)
            {
                var existing = await parameters.GetByIdAsync(id, cancellationToken);
                if (existing is null)
                    return Fail("Parameter not found. It may have been deleted.", HttpStatusCode.NotFound);
                parameter = existing;
            }
            else
            {
                parameter = new TestParameter();
            }

            // Doosri lab ka test yahan null aata hai. Inactive test chalega: pehle parameter bharo, phir test chalu karo
            var test = await tests.GetByIdAsync(request.TestId!.Value, cancellationToken);
            if (test is null)
                return Fail("This test is not available. Select another one.", HttpStatusCode.BadRequest);

            if (await parameters.NameExistsAsync(test.Id, request.Name, request.Id, cancellationToken))
                return Fail(NameTaken, HttpStatusCode.Conflict);

            parameter.TestId = test.Id;
            parameter.Test = test;
            parameter.Name = request.Name;
            parameter.Unit = request.Unit;
            parameter.CriticalLow = request.CriticalLow;
            parameter.CriticalHigh = request.CriticalHigh;
            parameter.IsActive = request.IsActive;
            if (request.Id is null)
                await parameters.AddAsync(parameter, cancellationToken);

            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (DuplicateKeyException ex) when (ex.IndexName is DbIndexes.TestParameterName)
            {
                // Do log ek saath save karein — unique index ne rok diya
                return Fail(NameTaken, HttpStatusCode.Conflict);
            }

            if (request.Id is null)
                return ApiResponse<TestParameterDto>.Success(TestParameterDto.From(parameter, 0), "Parameter added.", HttpStatusCode.Created);

            var rangeCount = await ranges.CountInParameterAsync(parameter.Id, cancellationToken);
            return ApiResponse<TestParameterDto>.Success(TestParameterDto.From(parameter, rangeCount), "Parameter updated.");
        }

        private static ApiResponse<TestParameterDto> Fail(string error, HttpStatusCode code) =>
            ApiResponse<TestParameterDto>.Fail(error, code);
    }
}
