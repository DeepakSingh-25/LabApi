using Lab.Application.Common;
using Lab.Application.Features.Bookings;
using Lab.Application.Features.Laboratory;
using Lab.Application.Interfaces.IRepository;
using Lab.Application.Interfaces.IService;
using Lab.Domain.Common;
using Lab.Domain.Entities;
using MediatR;
using System.Net;

namespace Lab.Application.Features.Reports
{
    public record ReportTestDto(
        Guid Id, string ReportCode, string TestName, int Version, string SampleType, string? SampleCode, DateTime? CollectedOn,
        string? Remarks, string? ApprovedBy, DateTime? ApprovedOn, List<ResultLineDto> Results);

    // Ek template = ek page (ya zyada). Template null = saada design
    public record ReportPageDto(ReportTemplateDto? Template, List<ReportTestDto> Tests);

    public record ReportDto(
        LetterheadDto Lab, string BookingCode, DateOnly BookingDate, PatientBriefDto Patient, string? DoctorName,
        bool ShowRanges, bool HighlightAbnormal, string? Note, List<ReportPageDto> Pages);

    // Ek booking ki approved reports. OrderId ho to sirf wahi test
    public record GetReportQuery(Guid BookingId, Guid? OrderId) : IRequest<ApiResponse<ReportDto>>;

    public class GetReportQueryHandler(
        ILabOrderRepository orders, ISettingsRepository settings, ICompanyRepository companies, ICurrentUserService currentUser)
        : IRequestHandler<GetReportQuery, ApiResponse<ReportDto>>
    {
        public async Task<ApiResponse<ReportDto>> Handle(GetReportQuery request, CancellationToken cancellationToken)
        {
            var approved = await orders.GetApprovedAsync(request.BookingId, cancellationToken);
            if (request.OrderId is { } id) approved = approved.FindAll(x => x.Id == id);
            if (approved.Count == 0)
                return ApiResponse<ReportDto>.Fail("No approved report found.", HttpStatusCode.NotFound);

            var templates = (await settings.GetTemplatesAsync(cancellationToken)).FindAll(x => x.IsActive);
            ReportTemplate? TemplateFor(TestOrder order) =>
                templates.Find(x => x.CategoryId == order.CategoryId) ?? templates.Find(x => x.CategoryId is null);

            var lab = await settings.GetAsync(cancellationToken);
            var company = await companies.GetByIdAsync(currentUser.CompanyId!.Value, cancellationToken);
            var booking = approved[0].Booking!;
            return ApiResponse<ReportDto>.Success(new(
                LetterheadDto.From(company!, lab), booking.Code, booking.BookingDate, PatientBriefDto.From(booking.Patient!), booking.Doctor?.Name,
                lab.ShowRanges, lab.HighlightAbnormal, lab.ReportNote,
                [.. approved.GroupBy(TemplateFor).Select(x => new ReportPageDto(
                    x.Key is null ? null : ReportTemplateDto.From(x.Key), [.. x.Select(ToDto)]))]));
        }

        private static ReportTestDto ToDto(TestOrder x) => new(
            x.Id, x.ReportCode, x.TestName, x.ReportVersion, x.SampleType, x.Sample?.Code, x.Sample?.CollectedOn.AsUtc(), x.Remarks,
            x.ApprovedBy, x.ApprovedOn.AsUtc(),
            [.. x.Results.Where(r => r.Attempt == x.Attempt).OrderBy(r => r.Position)
                .Select(r => new ResultLineDto(r.ParameterId, r.Name, r.Unit, r.Value, r.Flag, r.RangeText))]);
    }
}
