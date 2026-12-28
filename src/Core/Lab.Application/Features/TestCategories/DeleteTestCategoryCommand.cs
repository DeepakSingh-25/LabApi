using Lab.Application.Interfaces.IContext;
using Lab.Application.Interfaces.IRepository;
using Lab.Domain.Common;
using MediatR;
using System.Net;

namespace Lab.Application.Features.TestCategories
{
    // Soft delete — row DB mein rehti hai. Category mein test hon to delete nahi hoti
    public record DeleteTestCategoryCommand(Guid Id) : IRequest<ApiResponse<bool>>;

    public class DeleteTestCategoryCommandHandler(ITestCategoryRepository categories, ILabTestRepository tests, IUnitOfWork unitOfWork)
        : IRequestHandler<DeleteTestCategoryCommand, ApiResponse<bool>>
    {
        public async Task<ApiResponse<bool>> Handle(DeleteTestCategoryCommand request, CancellationToken cancellationToken)
        {
            var category = await categories.GetByIdAsync(request.Id, cancellationToken);
            if (category is null)
                return ApiResponse<bool>.Fail("Category not found. It may have been deleted.", HttpStatusCode.NotFound);

            var testCount = await tests.CountInCategoryAsync(category.Id, cancellationToken);
            if (testCount > 0)
                return ApiResponse<bool>.Fail(
                    $"This category still has {testCount} {(testCount == 1 ? "test" : "tests")}. Move or delete them first.",
                    HttpStatusCode.Conflict);

            categories.SoftDelete(category);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return ApiResponse<bool>.Success(true, "Category deleted.");
        }
    }
}
