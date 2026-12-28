using Lab.Application.Common;
using Lab.Application.Features.Insights;
using Lab.Application.Interfaces.IRepository;
using Lab.Domain.Constants;
using Lab.Domain.Entities;
using Lab.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Lab.Persistence.Repository
{
    public class InsightsRepository(ApplicationDbContext context) : IInsightsRepository
    {
        private IQueryable<Booking> Bookings(DateOnly from, DateOnly to) => context.Bookings.AsNoTracking()
            .Where(x => x.Status != BookingStatuses.Cancelled && x.BookingDate >= from && x.BookingDate <= to);

        public async Task<DashboardCounts> CountAsync(DateOnly today, CancellationToken cancellationToken = default)
        {
            var (start, end) = (today.StartUtc(), today.AddDays(1).StartUtc());
            var orders = await context.TestOrders.GroupBy(x => x.Status)
                .Select(x => new { x.Key, Count = x.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, cancellationToken);
            int Of(params string[] statuses) => statuses.Sum(s => orders.GetValueOrDefault(s));
            return new(
                await context.Patients.CountAsync(cancellationToken),
                await context.Patients.CountAsync(x => x.CreatedOn >= start && x.CreatedOn < end, cancellationToken),
                await Bookings(today, today).CountAsync(cancellationToken),
                Of(OrderStatuses.AwaitingSample),
                Of(OrderStatuses.Collected, OrderStatuses.Ready, OrderStatuses.Draft),
                Of(OrderStatuses.Submitted, OrderStatuses.Verified),
                Of(OrderStatuses.Approved));
        }

        public Task<Dictionary<DateOnly, int>> PatientsPerDayAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default) =>
            Bookings(from, to).Select(x => new { x.BookingDate, x.PatientId }).Distinct().GroupBy(x => x.BookingDate)
                .Select(x => new { x.Key, Count = x.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, cancellationToken);

        public Task<Dictionary<DateOnly, decimal>> CollectedPerDayAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default) =>
            context.Payments.Where(x => x.PaidOn >= from && x.PaidOn <= to).GroupBy(x => x.PaidOn)
                .Select(x => new { x.Key, Sum = x.Sum(p => p.IsRefund ? -p.Amount : p.Amount) })
                .ToDictionaryAsync(x => x.Key, x => x.Sum, cancellationToken);

        public Task<Dictionary<string, int>> BookingStatusesAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default) =>
            context.Bookings.Where(x => x.BookingDate >= from && x.BookingDate <= to).GroupBy(x => x.Status)
                .Select(x => new { x.Key, Count = x.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, cancellationToken);

        public async Task<Dictionary<string, int>> TestCategoriesAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
        {
            var counts = await context.TestOrders
                .Where(x => x.Status != OrderStatuses.Cancelled && x.Booking!.BookingDate >= from && x.Booking.BookingDate <= to)
                .GroupBy(x => x.CategoryId).Select(x => new { x.Key, Count = x.Count() }).ToListAsync(cancellationToken);
            var names = await CategoryNamesAsync(cancellationToken);
            return counts.GroupBy(x => names.GetValueOrDefault(x.Key, "Other")).ToDictionary(x => x.Key, x => x.Sum(c => c.Count));
        }

        public async Task<List<RevenueRowDto>> RevenuePerDayAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
        {
            var rows = await Bookings(from, to).GroupBy(x => x.BookingDate).Select(x => new
            {
                x.Key, Count = x.Count(), Gross = x.Sum(b => b.GrossAmount), Discount = x.Sum(b => b.DiscountAmount), Net = x.Sum(b => b.NetAmount),
                Due = x.Sum(b => b.NetAmount > b.PaidAmount ? b.NetAmount - b.PaidAmount : 0m)
            }).ToListAsync(cancellationToken);
            return [.. rows.Select(x => new RevenueRowDto(x.Key, x.Count, x.Gross, x.Discount, x.Net, 0, x.Due))];
        }

        public async Task<List<PatientRowDto>> VisitsPerDayAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
        {
            var visits = await Bookings(from, to).Select(x => new
            {
                x.BookingDate, Referred = x.DoctorId != null,
                Repeat = context.Bookings.Any(b => b.PatientId == x.PatientId && b.Number < x.Number && b.Status != BookingStatuses.Cancelled)
            }).ToListAsync(cancellationToken);
            return [.. visits.GroupBy(x => x.BookingDate).Select(x =>
                new PatientRowDto(x.Key, x.Count(v => !v.Repeat), x.Count(v => v.Repeat), x.Count(), x.Count(v => v.Referred)))];
        }

        public async Task<List<TestRowDto>> TestsAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
        {
            var orders = await context.TestOrders.AsNoTracking()
                .Where(x => x.Status != OrderStatuses.Cancelled && x.Booking!.BookingDate >= from && x.Booking.BookingDate <= to)
                .Select(x => new { x.TestId, x.TestCode, x.TestName, x.CategoryId, x.Status, x.ApprovedOn, x.CreatedOn, CollectedOn = (DateTime?)x.Sample!.CollectedOn })
                .ToListAsync(cancellationToken);
            var names = await CategoryNamesAsync(cancellationToken);
            return [.. orders.GroupBy(x => x.TestId).Select(x =>
            {
                // Naam badla ho to sabse naya
                var latest = x.MaxBy(o => o.CreatedOn)!;
                var hours = x.Where(o => o.Status == OrderStatuses.Approved && o.CollectedOn < o.ApprovedOn)
                    .Select(o => (o.ApprovedOn!.Value - o.CollectedOn!.Value).TotalHours).ToList();
                var done = x.Count(o => o.Status == OrderStatuses.Approved);
                return new TestRowDto(latest.TestCode, latest.TestName, names.GetValueOrDefault(latest.CategoryId, "Other"), done, x.Count() - done,
                    hours.Count == 0 ? null : Math.Round(hours.Average(), 1));
            }).OrderByDescending(x => x.Completed + x.Pending).ThenBy(x => x.Name)];
        }

        public async Task<List<StockRowDto>> StockAsync(DateOnly from, DateOnly to, DateOnly expiringBefore, CancellationToken cancellationToken = default)
        {
            var items = await context.InventoryItems.AsNoTracking().Include(x => x.Batches).OrderBy(x => x.Name).ToListAsync(cancellationToken);
            var moves = await context.StockMovements.Where(x => x.MovedOn <= to).GroupBy(x => new { x.ItemId, x.IsOut }).Select(x => new
            {
                x.Key.ItemId, x.Key.IsOut,
                Before = x.Sum(m => m.MovedOn < from ? m.Quantity : 0m), During = x.Sum(m => m.MovedOn >= from ? m.Quantity : 0m),
                Priced = x.Sum(m => m.UnitCost != null ? m.Quantity : 0m), Cost = x.Sum(m => m.UnitCost != null ? m.Quantity * m.UnitCost.Value : 0m)
            }).ToListAsync(cancellationToken);
            return [.. items.Select(item =>
            {
                var into = moves.Find(x => x.ItemId == item.Id && !x.IsOut);
                var outOf = moves.Find(x => x.ItemId == item.Id && x.IsOut);
                var opening = (into?.Before ?? 0) - (outOf?.Before ?? 0);
                var closing = opening + (into?.During ?? 0) - (outOf?.During ?? 0);
                // Kharid ka ausat daam; daam kabhi likha hi nahi to value nahi pata
                decimal? value = into is { Priced: > 0 } ? decimal.Round(closing * into.Cost / into.Priced, 2) : null;
                return new StockRowDto(item.Code, item.Name, item.Category, item.Unit, opening, into?.During ?? 0, outOf?.During ?? 0, closing, value,
                    item.IsActive && item.Batches.Sum(b => b.Quantity) <= item.MinStock, item.Batches.Count(b => b.Quantity > 0 && b.ExpiryDate <= expiringBefore));
            })];
        }

        public async Task<List<ReferralRowDto>> ReferralsAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
        {
            var rows = await Bookings(from, to).Where(x => x.DoctorId != null).GroupBy(x => x.DoctorId!.Value)
                .Select(x => new { x.Key, Count = x.Count(), Revenue = x.Sum(b => b.NetAmount), Last = x.Max(b => b.BookingDate) }).ToListAsync(cancellationToken);
            var doctors = await context.Doctors.IgnoreQueryFilters([ApplicationDbContext.SoftDeleteFilter]).AsNoTracking()
                .ToDictionaryAsync(x => x.Id, cancellationToken);
            return [.. rows.Select(x => new ReferralRowDto(x.Key, doctors[x.Key].Name, doctors[x.Key].Hospital, x.Count, x.Revenue, x.Last))
                .OrderByDescending(x => x.Bookings).ThenBy(x => x.DoctorName)];
        }

        // Delete hui category ke purane test bhi apne naam se dikhte hain
        private Task<Dictionary<Guid, string>> CategoryNamesAsync(CancellationToken cancellationToken) =>
            context.TestCategories.IgnoreQueryFilters([ApplicationDbContext.SoftDeleteFilter]).ToDictionaryAsync(x => x.Id, x => x.Name, cancellationToken);
    }
}
