using Lab.Application.Common.Validation;
using Lab.Application.Interfaces.IRepository;
using Lab.Domain.Common;
using MediatR;

namespace Lab.Application.Features.LabTests
{
    // Naam ke kram mein, ek page
    public record SearchLabTestsQuery(string? Text, bool? IsActive = null, Guid? CategoryId = null, int Skip = 0, int Take = 30)
        : IRequest<ApiResponse<DataGridResult<LabTestDto>>>, IPagedQuery;

    public class SearchLabTestsQueryValidator : PagedQueryValidator<SearchLabTestsQuery>;

    public class SearchLabTestsQueryHandler(ILabTestRepository tests, ITestParameterRepository parameters)
        : IRequestHandler<SearchLabTestsQuery, ApiResponse<DataGridResult<LabTestDto>>>
    {
        public async Task<ApiResponse<DataGridResult<LabTestDto>>> Handle(SearchLabTestsQuery request, CancellationToken cancellationToken)
        {
            var (rows, total) = await tests.SearchAsync(
                request.Text, request.IsActive, request.CategoryId, request.Skip, request.Take, cancellationToken);
            var counts = await parameters.CountByTestAsync([.. rows.Select(x => x.Id)], cancellationToken);
            return ApiResponse<DataGridResult<LabTestDto>>.Success(new([.. rows.Select(x => LabTestDto.From(x, counts.GetValueOrDefault(x.Id)))], total));
        }
    }
}
