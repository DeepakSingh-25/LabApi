using Lab.Domain.Entities;

namespace Lab.Application.Interfaces.IRepository
{
    public enum BookingView { All, Outstanding, Refundable, AwaitingSample }

    public record BookingFilter(
        string? Text, BookingView View, string? Status, DateOnly? From, DateOnly? To, int Skip, int Take);

    // Company filter ApplicationDbContext khud lagata hai (ICompanyOwned)
    public interface IBookingRepository : IRepository<Booking>
    {
        // Patient, doctor, items aur orders ke saath; nayi pehle. AwaitingSample mein purani tareekh pehle
        Task<(List<Booking> Rows, int Total)> SearchAsync(BookingFilter filter, CancellationToken cancellationToken = default);
        // Sab kuch ke saath, badalne ke liye (tracked)
        Task<Booking?> GetFullAsync(Guid id, CancellationToken cancellationToken = default);
        Task<int> NextNumberAsync(CancellationToken cancellationToken = default);
        Task<(List<Booking> Rows, int Total)> GetByPatientAsync(Guid patientId, int skip, int take, CancellationToken cancellationToken = default);
        Task<int> CountForPatientAsync(Guid patientId, CancellationToken cancellationToken = default);
        Task<int> CountForDoctorAsync(Guid doctorId, CancellationToken cancellationToken = default);
        Task<int> CountForTestAsync(Guid testId, CancellationToken cancellationToken = default);
        Task<(List<Payment> Rows, int Total)> SearchPaymentsAsync(
            string? text, bool isRefund, DateOnly? from, DateOnly? to, int skip, int take, CancellationToken cancellationToken = default);
        // Kaam shuru hone se pehle hi; poori row hatti hai
        void Remove(BookingItem item);
        void Remove(TestOrder order);
    }
}
