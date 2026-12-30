using Lab.Application.Common.Validation;
using Lab.Application.Interfaces.IRepository;
using Lab.Domain.Common;
using MediatR;

namespace Lab.Application.Features.Packages
{
    // Naam ke kram mein, ek page. Text package ke andar ke test ka naam / code bhi dhoondta hai
    public record SearchPackagesQuery(string? Text, bool? IsActive = null, int Skip = 0, int Take = 30)
        : IRequest<ApiResponse<DataGridResult<PackageDto>>>, IPagedQuery;

    public class SearchPackagesQueryValidator : PagedQueryValidator<SearchPackagesQuery>;

    public class SearchPackagesQueryHandler(IPackageRepository packages)
        : IRequestHandler<SearchPackagesQuery, ApiResponse<DataGridResult<PackageDto>>>
    {
        public async Task<ApiResponse<DataGridResult<PackageDto>>> Handle(SearchPackagesQuery request, CancellationToken cancellationToken)
        {
            var (rows, total) = await packages.SearchAsync(request.Text, request.IsActive, request.Skip, request.Take, cancellationToken);
            return ApiResponse<DataGridResult<PackageDto>>.Success(new([.. rows.Select(PackageDto.From)], total));
        }
    }
}
