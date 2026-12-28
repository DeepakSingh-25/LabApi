using FluentValidation;
using Lab.Application.Interfaces.IRepository;
using Lab.Domain.Common;
using MediatR;

namespace Lab.Application.Features.Patients
{
    // Lab mein hazaaron patient hote hain, isliye list thodi-thodi jaati hai
    public record SearchPatientsQuery(string? Text, bool? IsActive, int Skip = 0, int Take = 30)
        : IRequest<ApiResponse<DataGridResult<PatientDto>>>;

    public class SearchPatientsQueryValidator : AbstractValidator<SearchPatientsQuery>
    {
        public SearchPatientsQueryValidator()
        {
            RuleFor(x => x.Text).MaximumLength(100).WithMessage("Search must be 100 characters or fewer");
            RuleFor(x => x.Skip).GreaterThanOrEqualTo(0).WithMessage("Skip can't be negative");
            RuleFor(x => x.Take).InclusiveBetween(1, 100).WithMessage("Take must be from 1 to 100");
        }
    }

    public class SearchPatientsQueryHandler(IPatientRepository patients)
        : IRequestHandler<SearchPatientsQuery, ApiResponse<DataGridResult<PatientDto>>>
    {
        public async Task<ApiResponse<DataGridResult<PatientDto>>> Handle(SearchPatientsQuery request, CancellationToken cancellationToken)
        {
            var (rows, total) = await patients.SearchAsync(request.Text, request.IsActive, request.Skip, request.Take, cancellationToken);
            return ApiResponse<DataGridResult<PatientDto>>.Success(new([.. rows.Select(PatientDto.From)], total));
        }
    }
}
