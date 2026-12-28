using Lab.Application.Common;
using Lab.Domain.Entities;

namespace Lab.Application.Features.Bookings
{
    public record PatientBriefDto(
        Guid Id, string Code, string Name, string Gender, DateOnly DateOfBirth, bool IsDobEstimated, string MobileNo)
    {
        public static PatientBriefDto From(Patient x) => new(
            x.Id, x.Code, x.LastName is null ? x.FirstName : $"{x.FirstName} {x.LastName}", x.Gender, x.DateOfBirth, x.IsDobEstimated, x.MobileNo);
    }

    public record BookingItemDto(Guid? TestId, Guid? PackageId, string Code, string Name, decimal Price);

    public record BookingTestDto(Guid Id, string Code, string TestName, string SampleType, string? Container, string Status);

    public record BookingDto(
        Guid Id, string Code, string InvoiceCode, DateOnly BookingDate, PatientBriefDto Patient, Guid? DoctorId, string? DoctorName,
        bool IsHomeCollection, string Status, string? Notes, string? CancelReason, List<BookingItemDto> Items, List<BookingTestDto> Tests,
        decimal GrossAmount, decimal DiscountAmount, decimal TaxPercent, decimal TaxAmount, decimal NetAmount, decimal PaidAmount,
        decimal Balance, decimal Refundable, bool CanChangeTests, DateTime CreatedOn)
    {
        // Patient, Doctor, Items, Orders, Samples saath mein load hone chahiye
        public static BookingDto From(Booking x) => new(
            x.Id, x.Code, x.InvoiceCode, x.BookingDate, PatientBriefDto.From(x.Patient!), x.DoctorId, x.Doctor?.Name,
            x.IsHomeCollection, x.Status, x.Notes, x.CancelReason,
            [.. x.Items.OrderBy(i => i.PackageId is null).ThenBy(i => i.Name).Select(i => new BookingItemDto(i.TestId, i.PackageId, i.Code, i.Name, i.Price))],
            [.. x.Orders.OrderBy(o => o.Sequence).Select(o => new BookingTestDto(o.Id, o.Code, o.TestName, o.SampleType, o.Container, o.Status))],
            x.GrossAmount, x.DiscountAmount, x.TaxPercent, x.TaxAmount, x.NetAmount, x.PaidAmount, x.Balance, x.Refundable,
            x.CanChangeTests, x.CreatedOn.AsUtc());
    }

    public record PaymentDto(
        Guid Id, string Code, Guid BookingId, string InvoiceCode, string PatientName, bool IsRefund, decimal Amount, string Method,
        DateOnly PaidOn, string? Reference, string? Reason)
    {
        // Booking aur uska Patient saath mein load hona chahiye
        public static PaymentDto From(Payment x) => new(
            x.Id, x.Code, x.BookingId, x.Booking!.InvoiceCode, PatientBriefDto.From(x.Booking.Patient!).Name, x.IsRefund, x.Amount, x.Method,
            x.PaidOn, x.Reference, x.Reason);
    }

    // Bill ya report ke upar chhapta hai
    public record LetterheadDto(
        string Name, string? Logo, string? Accreditation, string? Address, string? Phone, string? Email, string? Website, string Gstin)
    {
        public static LetterheadDto From(Company x, LabSettings settings)
        {
            var place = string.Join(" ", new[] { x.City, x.State, x.Pincode }.Where(p => !string.IsNullOrWhiteSpace(p)));
            var address = string.Join(", ", new[] { x.AddressLine1, x.AddressLine2, place }.Where(p => !string.IsNullOrWhiteSpace(p)));
            return new(x.TradeName ?? x.LegalName, settings.Logo, settings.Accreditation, address, x.Phone, x.Email, x.Website, x.Labin);
        }
    }

    public record InvoiceDto(LetterheadDto Lab, BookingDto Booking, List<PaymentDto> Payments, string? Note);
}
