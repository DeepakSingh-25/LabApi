using Lab.Application.Common.Validation;
using Lab.Application.Interfaces.IRepository;
using Lab.Domain.Common;
using MediatR;

namespace Lab.Application.Features.TestParameters
{
    // Test ke naam ke kram mein; ek test ke parameters saath
    public record SearchTestParametersQuery(string? Text, bool? IsActive = null, Guid? TestId = null, int Skip = 0, int Take = 30)
        : IRequest<ApiResponse<DataGridResult<TestParameterDto>>>, IPagedQuery;

    public class SearchTestParametersQueryValidator : PagedQueryValidator<SearchTestParametersQuery>;

    public class SearchTestParametersQueryHandler(ITestParameterRepository parameters, IReferenceRangeRepository ranges)
        : IRequestHandler<SearchTestParametersQuery, ApiResponse<DataGridResult<TestParameterDto>>>
    {
        public async Task<ApiResponse<DataGridResult<TestParameterDto>>> Handle(SearchTestParametersQuery request, CancellationToken cancellationToken)
        {
            var (rows, total) = await parameters.SearchAsync(
                new(request.Text, request.IsActive, request.TestId, null, false, request.Skip, request.Take), cancellationToken);
            var counts = await ranges.CountByParameterAsync([.. rows.Select(x => x.Id)], cancellationToken);
            return ApiResponse<DataGridResult<TestParameterDto>>.Success(new([.. rows.Select(x => TestParameterDto.From(x, counts.GetValueOrDefault(x.Id)))], total));
        }
    }
}
