using Lab.Application.Common.Validation;
using Lab.Application.Features.TestParameters;
using Lab.Application.Interfaces.IRepository;
using Lab.Domain.Common;
using MediatR;

namespace Lab.Application.Features.ReferenceRanges
{
    // Ek row = ek parameter apni saari ranges ke saath; jiski range nahi bani wo bhi
    public record SearchReferenceRangesQuery(string? Text, Guid? TestId = null, Guid? ParameterId = null, bool WithoutRange = false, int Skip = 0, int Take = 30)
        : IRequest<ApiResponse<DataGridResult<ParameterRangesDto>>>, IPagedQuery;

    public class SearchReferenceRangesQueryValidator : PagedQueryValidator<SearchReferenceRangesQuery>;

    public class SearchReferenceRangesQueryHandler(ITestParameterRepository parameters, IReferenceRangeRepository ranges)
        : IRequestHandler<SearchReferenceRangesQuery, ApiResponse<DataGridResult<ParameterRangesDto>>>
    {
        public async Task<ApiResponse<DataGridResult<ParameterRangesDto>>> Handle(SearchReferenceRangesQuery request, CancellationToken cancellationToken)
        {
            var (rows, total) = await parameters.SearchAsync(
                new(request.Text, null, request.TestId, request.ParameterId, request.WithoutRange, request.Skip, request.Take), cancellationToken);
            var found = (await ranges.GetByParametersAsync([.. rows.Select(x => x.Id)], cancellationToken)).ToLookup(x => x.ParameterId);
            return ApiResponse<DataGridResult<ParameterRangesDto>>.Success(new([.. rows.Select(x =>
                new ParameterRangesDto(TestParameterDto.From(x, found[x.Id].Count()), [.. found[x.Id].Select(ReferenceRangeDto.From)]))], total));
        }
    }
}
