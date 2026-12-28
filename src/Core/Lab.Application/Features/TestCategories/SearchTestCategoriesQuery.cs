using Lab.Application.Common.Validation;
using Lab.Application.Interfaces.IRepository;
using Lab.Domain.Common;
using MediatR;

namespace Lab.Application.Features.TestCategories
{
    // Naam ke kram mein, ek page
    public record SearchTestCategoriesQuery(string? Text, bool? IsActive = null, int Skip = 0, int Take = 30)
        : IRequest<ApiResponse<DataGridResult<TestCategoryDto>>>, IPagedQuery;

    public class SearchTestCategoriesQueryValidator : PagedQueryValidator<SearchTestCategoriesQuery>;

    public class SearchTestCategoriesQueryHandler(ITestCategoryRepository categories, ILabTestRepository tests)
        : IRequestHandler<SearchTestCategoriesQuery, ApiResponse<DataGridResult<TestCategoryDto>>>
    {
        public async Task<ApiResponse<DataGridResult<TestCategoryDto>>> Handle(SearchTestCategoriesQuery request, CancellationToken cancellationToken)
        {
            var (rows, total) = await categories.SearchAsync(request.Text, request.IsActive, request.Skip, request.Take, cancellationToken);
            var counts = await tests.CountByCategoryAsync([.. rows.Select(x => x.Id)], cancellationToken);
            return ApiResponse<DataGridResult<TestCategoryDto>>.Success(new([.. rows.Select(x => TestCategoryDto.From(x, counts.GetValueOrDefault(x.Id)))], total));
        }
    }
}
