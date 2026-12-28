using Lab.Application.Common;
using Lab.Application.Features.Bookings;
using Lab.Domain.Constants;
using Lab.Domain.Entities;

namespace Lab.Application.Features.Laboratory
{
    public record LabOrderDto(
        Guid Id, string Code, string ReportCode, Guid BookingId, string BookingCode, DateOnly BookingDate, PatientBriefDto Patient,
        string? DoctorName, string TestCode, string TestName, string SampleType, string? SampleCode, DateTime? CollectedOn, DateTime? DueOn,
        string Status, string Priority, Guid? TechnicianId, string? TechnicianName, int Attempt, int ReportVersion, bool IsCritical,
        string? EnteredBy, DateTime? EnteredOn, string? VerifiedBy, DateTime? VerifiedOn, string? ApprovedBy, DateTime? ApprovedOn)
    {
        // Booking, Patient, Doctor, Sample, Technician, Results saath mein load hone chahiye
        public static LabOrderDto From(TestOrder x) => new(
            x.Id, x.Code, x.ReportCode, x.BookingId, x.Booking!.Code, x.Booking.BookingDate, PatientBriefDto.From(x.Booking.Patient!),
            x.Booking.Doctor?.Name, x.TestCode, x.TestName, x.SampleType, x.Sample?.Code, x.Sample?.CollectedOn.AsUtc(),
            x.DueHours is { } hours ? x.Sample?.CollectedOn.AddHours(hours).AsUtc() : null,
            x.Status, x.Priority, x.TechnicianId, x.Technician?.FullName, x.Attempt, x.ReportVersion,
            x.Results.Exists(r => r.Attempt == x.Attempt && ResultFlags.IsCritical(r.Flag)),
            x.EnteredBy, x.EnteredOn.AsUtc(), x.VerifiedBy, x.VerifiedOn.AsUtc(), x.ApprovedBy, x.ApprovedOn.AsUtc());
    }

    // Critical limit likhte waqt hi dikhti hai; asli flag server save par lagata hai
    public record ResultLineDto(Guid? ParameterId, string Name, string? Unit, string? Value, string? Flag, string? RangeText);

    public record PastAttemptDto(int Attempt, string? RetestReason, List<ResultLineDto> Results);

    public record LabOrderDetailDto(
        LabOrderDto Order, List<ResultLineDto> Lines, string? Remarks, string? VerifierRemarks, string? RetestReason, List<PastAttemptDto> Past);

    public record RetestDto(
        Guid Id, string OrderCode, string BookingCode, string PatientName, string TestName, int Attempt, string Reason,
        string RequestedBy, DateTime RequestedOn, string Status);

}
