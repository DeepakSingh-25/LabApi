using Lab.Application.Interfaces.IRepository;
using Lab.Domain.Constants;
using Lab.Domain.Entities;
using Lab.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Lab.Persistence.Repository
{
    public class BookingRepository(ApplicationDbContext context) : Repository<Booking>(context), IBookingRepository
    {
        private const int FirstNumber = 1001;

        public async Task<(List<Booking> Rows, int Total)> SearchAsync(BookingFilter filter, CancellationToken cancellationToken = default)
        {
            var query = Context.Matching(filter.Text).AsNoTracking();
            if (filter.Status is { } status) query = query.Where(x => x.Status == status);
            if (filter.From is { } from) query = query.Where(x => x.BookingDate >= from);
            if (filter.To is { } to) query = query.Where(x => x.BookingDate <= to);
            query = filter.View switch
            {
                BookingView.Outstanding => query.Where(x => x.Status != BookingStatuses.Cancelled && x.NetAmount > x.PaidAmount),
                BookingView.Refundable => query.Where(x => x.Status == BookingStatuses.Cancelled ? x.PaidAmount > 0 : x.PaidAmount > x.NetAmount),
                BookingView.AwaitingSample => query.Where(x => x.Orders.Any(o => o.Status == OrderStatuses.AwaitingSample)),
                _ => query
            };

            var total = await query.CountAsync(cancellationToken);
            var sorted = filter.View == BookingView.AwaitingSample
                ? query.OrderBy(x => x.BookingDate).ThenBy(x => x.Number)
                : query.OrderByDescending(x => x.Number);
            var rows = await sorted.Skip(filter.Skip).Take(filter.Take)
                .Include(x => x.Patient).Include(x => x.Doctor).Include(x => x.Items).Include(x => x.Orders).Include(x => x.Samples)
                .AsSplitQuery().ToListAsync(cancellationToken);
            return (rows, total);
        }

        public Task<Booking?> GetFullAsync(Guid id, CancellationToken cancellationToken = default) =>
            Set.Include(x => x.Patient).Include(x => x.Doctor).Include(x => x.Items)
                .Include(x => x.Orders).Include(x => x.Samples).Include(x => x.Payments)
                .AsSplitQuery().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        public async Task<int> NextNumberAsync(CancellationToken cancellationToken = default) =>
            (await Set.IgnoreQueryFilters([ApplicationDbContext.SoftDeleteFilter]).MaxAsync(x => (int?)x.Number, cancellationToken)
                ?? FirstNumber - 1) + 1;

        public Task<(List<Booking> Rows, int Total)> GetByPatientAsync(
            Guid patientId, int skip, int take, CancellationToken cancellationToken = default) =>
            Set.AsNoTracking().Where(x => x.PatientId == patientId).OrderByDescending(x => x.Number)
                .Include(x => x.Patient).Include(x => x.Doctor).Include(x => x.Items).Include(x => x.Orders).Include(x => x.Samples)
                .AsSplitQuery().PageAsync(skip, take, cancellationToken);

        public Task<int> CountForPatientAsync(Guid patientId, CancellationToken cancellationToken = default) =>
            Set.CountAsync(x => x.PatientId == patientId, cancellationToken);

        public Task<int> CountForDoctorAsync(Guid doctorId, CancellationToken cancellationToken = default) =>
            Set.CountAsync(x => x.DoctorId == doctorId, cancellationToken);

        public Task<int> CountForTestAsync(Guid testId, CancellationToken cancellationToken = default) =>
            Set.CountAsync(x => x.Orders.Any(o => o.TestId == testId), cancellationToken);

        public async Task<(List<Payment> Rows, int Total)> SearchPaymentsAsync(
            string? text, bool isRefund, DateOnly? from, DateOnly? to, int skip, int take, CancellationToken cancellationToken = default)
        {
            var query = Context.Payments.AsNoTracking().Where(x => x.IsRefund == isRefund);
            if (!string.IsNullOrWhiteSpace(text))
            {
                var bookings = Context.Matching(text).Select(b => b.Id);
                query = query.Where(x => bookings.Contains(x.BookingId));
            }
            if (from is not null) query = query.Where(x => x.PaidOn >= from);
            if (to is not null) query = query.Where(x => x.PaidOn <= to);

            var total = await query.CountAsync(cancellationToken);
            var rows = await query.OrderByDescending(x => x.PaidOn).ThenByDescending(x => x.CreatedOn).Skip(skip).Take(take)
                .Include(x => x.Booking!.Patient).ToListAsync(cancellationToken);
            return (rows, total);
        }

        public void Remove(BookingItem item) => Context.Remove(item);
        public void Remove(TestOrder order) => Context.Remove(order);
    }
}
