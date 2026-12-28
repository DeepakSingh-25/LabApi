using Lab.Application.Common.Validation;
using Lab.Application.Interfaces.IRepository;
using Lab.Domain.Common;
using MediatR;

namespace Lab.Application.Features.Doctors
{
    // Naam ke kram mein, ek page
    public record SearchDoctorsQuery(string? Text, bool? IsActive = null, int Skip = 0, int Take = 30)
        : IRequest<ApiResponse<DataGridResult<DoctorDto>>>, IPagedQuery;

    public class SearchDoctorsQueryValidator : PagedQueryValidator<SearchDoctorsQuery>;

    public class SearchDoctorsQueryHandler(IDoctorRepository doctors)
        : IRequestHandler<SearchDoctorsQuery, ApiResponse<DataGridResult<DoctorDto>>>
    {
        public async Task<ApiResponse<DataGridResult<DoctorDto>>> Handle(SearchDoctorsQuery request, CancellationToken cancellationToken)
        {
            var (rows, total) = await doctors.SearchAsync(request.Text, request.IsActive, request.Skip, request.Take, cancellationToken);
            return ApiResponse<DataGridResult<DoctorDto>>.Success(new([.. rows.Select(DoctorDto.From)], total));
        }
    }
}
