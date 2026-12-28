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

namespace Lab.Application.Features.TestCategories
{
    // 1. Request — add aur edit dono. Id null = nayi category (Id URL se aata hai, body se nahi)
    public record SaveTestCategoryCommand(string Code, string Name, string? Description, bool IsActive = true)
        : IRequest<ApiResponse<TestCategoryDto>>
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public Guid? Id { get; init; }
        public string Code { get; init; } = (Code ?? "").Trim().ToUpperInvariant();
        public string Name { get; init; } = (Name ?? "").Trim();
        public string? Description { get; init; } = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim();
    }

    // 2. Validation
    public class SaveTestCategoryCommandValidator : AbstractValidator<SaveTestCategoryCommand>
    {
        public SaveTestCategoryCommandValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;

            RuleFor(x => x.Code).NotEmpty().WithMessage("Category Code is required")
                .MaximumLength(20).WithMessage("Category Code must be 20 characters or fewer")
                .Matches("^[A-Z0-9-]+$").WithMessage("Category Code can have only letters, numbers and hyphens");

            RuleFor(x => x.Name).NotEmpty().WithMessage("Category Name is required")
                .MaximumLength(100).WithMessage("Category Name must be 100 characters or fewer");

            RuleFor(x => x.Description)
                .MaximumLength(500).WithMessage("Description must be 500 characters or fewer");
        }
    }

    // 3. Handler
    public class SaveTestCategoryCommandHandler(
        ICurrentUserService currentUser,
        ITestCategoryRepository categories,
        ILabTestRepository tests,
        IUnitOfWork unitOfWork)
        : IRequestHandler<SaveTestCategoryCommand, ApiResponse<TestCategoryDto>>
    {
        private const string CodeTaken = "This category code is already in use.";
        private const string NameTaken = "This category name is already in use.";

        public async Task<ApiResponse<TestCategoryDto>> Handle(SaveTestCategoryCommand request, CancellationToken cancellationToken)
        {
            if (currentUser.CompanyId is null)
                return Fail("Company not linked. Please contact support.", HttpStatusCode.Conflict);

            TestCategory category;
            if (request.Id is { } id)
            {
                // Doosri lab ki Id bhi yahan null aati hai
                var existing = await categories.GetByIdAsync(id, cancellationToken);
                if (existing is null)
                    return Fail("Category not found. It may have been deleted.", HttpStatusCode.NotFound);
                category = existing;
            }
            else
            {
                category = new TestCategory();
            }

            if (await categories.CodeExistsAsync(request.Code, request.Id, cancellationToken))
                return Fail(CodeTaken, HttpStatusCode.Conflict);
            if (await categories.NameExistsAsync(request.Name, request.Id, cancellationToken))
                return Fail(NameTaken, HttpStatusCode.Conflict);

            category.Code = request.Code;
            category.Name = request.Name;
            category.Description = request.Description;
            category.IsActive = request.IsActive;
            if (request.Id is null)
                await categories.AddAsync(category, cancellationToken);

            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (DuplicateKeyException ex) when (ex.IndexName is DbIndexes.TestCategoryCode or DbIndexes.TestCategoryName)
            {
                // Do log ek saath save karein — unique index ne rok diya
                return Fail(ex.IndexName == DbIndexes.TestCategoryCode ? CodeTaken : NameTaken, HttpStatusCode.Conflict);
            }

            if (request.Id is null)
                return ApiResponse<TestCategoryDto>.Success(TestCategoryDto.From(category, 0), "Category added.", HttpStatusCode.Created);

            var testCount = await tests.CountInCategoryAsync(category.Id, cancellationToken);
            return ApiResponse<TestCategoryDto>.Success(TestCategoryDto.From(category, testCount), "Category updated.");
        }

        private static ApiResponse<TestCategoryDto> Fail(string error, HttpStatusCode code) =>
            ApiResponse<TestCategoryDto>.Fail(error, code);
    }
}
