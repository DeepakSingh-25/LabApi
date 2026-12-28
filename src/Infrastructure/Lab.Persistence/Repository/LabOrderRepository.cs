using Lab.Application.Interfaces.IRepository;
using Lab.Domain.Constants;
using Lab.Domain.Entities;
using Lab.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Lab.Persistence.Repository
{
    public class LabOrderRepository(ApplicationDbContext context) : Repository<TestOrder>(context), ILabOrderRepository
    {
        public async Task<(List<TestOrder> Rows, int Total)> SearchAsync(
            string? text, IReadOnlyCollection<string> statuses, bool oldestFirst, DateOnly? from, DateOnly? to, int skip, int take,
            CancellationToken cancellationToken = default)
        {
            var query = Set.AsNoTracking().Where(x => statuses.Contains(x.Status));
            if (!string.IsNullOrWhiteSpace(text))
            {
                // Test ke naam se bhi: "cbc"
                var bookings = Context.Matching(text).Select(b => b.Id);
                var name = text.Trim();
                query = query.Where(x => bookings.Contains(x.BookingId) || x.TestName.Contains(name) || x.TestCode == name);
            }
            if (from is not null) query = query.Where(x => x.Booking!.BookingDate >= from);
            if (to is not null) query = query.Where(x => x.Booking!.BookingDate <= to);

            var total = await query.CountAsync(cancellationToken);
            var sorted = oldestFirst
                ? query.OrderByDescending(x => x.PriorityRank).ThenBy(x => x.Booking!.Number).ThenBy(x => x.Sequence)
                : query.OrderByDescending(x => x.ApprovedOn ?? x.VerifiedOn).ThenByDescending(x => x.Booking!.Number).ThenBy(x => x.Sequence);
            var rows = await Full(sorted.Skip(skip).Take(take)).ToListAsync(cancellationToken);
            return (rows, total);
        }

        public Task<TestOrder?> GetFullAsync(Guid id, CancellationToken cancellationToken = default) =>
            Full(Set).Include(x => x.Booking!.Orders).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        public Task<List<TestOrder>> GetBySampleAsync(Guid sampleId, CancellationToken cancellationToken = default) =>
            Full(Set).Include(x => x.Booking!.Orders).Where(x => x.SampleId == sampleId).ToListAsync(cancellationToken);

        public Task<List<TestOrder>> GetApprovedAsync(Guid bookingId, CancellationToken cancellationToken = default) =>
            Full(Set.AsNoTracking().Where(x => x.BookingId == bookingId && x.Status == OrderStatuses.Approved))
                .OrderBy(x => x.Sequence).ToListAsync(cancellationToken);

        public async Task<(List<Retest> Rows, int Total)> SearchRetestsAsync(
            string? text, int skip, int take, CancellationToken cancellationToken = default)
        {
            var query = Context.Retests.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(text))
            {
                var bookings = Context.Matching(text).Select(b => b.Id);
                var name = text.Trim();
                query = query.Where(x => bookings.Contains(x.Order!.BookingId) || x.Order.TestName.Contains(name));
            }
            var total = await query.CountAsync(cancellationToken);
            var rows = await query.OrderByDescending(x => x.CreatedOn).Skip(skip).Take(take)
                .Include(x => x.Order!.Booking!.Patient).Include(x => x.Order!.Sample).ToListAsync(cancellationToken);
            return (rows, total);
        }

        public void Remove(TestResult result) => Context.Remove(result);

        private static IQueryable<TestOrder> Full(IQueryable<TestOrder> query) =>
            query.Include(x => x.Booking!.Patient).Include(x => x.Booking!.Doctor).Include(x => x.Sample).Include(x => x.Technician)
                .Include(x => x.Results).Include(x => x.Retests).AsSplitQuery();
    }

    public class SampleRepository(ApplicationDbContext context) : Repository<Sample>(context), ISampleRepository
    {
        public async Task<(List<Sample> Rows, int Total)> SearchAsync(
            string? text, string? status, int skip, int take, CancellationToken cancellationToken = default)
        {
            var query = Set.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(text))
            {
                var bookings = Context.Matching(text).Select(b => b.Id);
                query = query.Where(x => bookings.Contains(x.BookingId));
            }
            if (status is not null) query = query.Where(x => x.Status == status);

            var total = await query.CountAsync(cancellationToken);
            var rows = await query.OrderByDescending(x => x.CollectedOn).ThenByDescending(x => x.Code).Skip(skip).Take(take)
                .Include(x => x.Booking!.Patient).ToListAsync(cancellationToken);
            return (rows, total);
        }
    }

    public class SettingsRepository(ApplicationDbContext context) : Repository<LabSettings>(context), ISettingsRepository
    {
        public async Task<LabSettings> GetAsync(CancellationToken cancellationToken = default) =>
            await Set.AsNoTracking().FirstOrDefaultAsync(cancellationToken) ?? new LabSettings();

        public async Task<LabSettings> GetForUpdateAsync(CancellationToken cancellationToken = default)
        {
            var settings = await Set.FirstOrDefaultAsync(cancellationToken);
            if (settings is null)
            {
                settings = new LabSettings();
                await Set.AddAsync(settings, cancellationToken);
            }
            return settings;
        }

        public Task<(List<ReportTemplate> Rows, int Total)> SearchTemplatesAsync(string? text, int skip, int take, CancellationToken cancellationToken = default)
        {
            var query = Context.ReportTemplates.AsNoTracking();
            if (ListQueries.Term(text) is { } term) query = query.Where(x => x.Name.Contains(term) || x.Category!.Name.Contains(term));
            return query.OrderBy(x => x.Name).ThenBy(x => x.Id).Include(x => x.Category).PageAsync(skip, take, cancellationToken);
        }

        public Task<List<ReportTemplate>> GetTemplatesAsync(CancellationToken cancellationToken = default) =>
            Context.ReportTemplates.AsNoTracking().Include(x => x.Category).OrderBy(x => x.Name).ToListAsync(cancellationToken);

        public Task<ReportTemplate?> GetTemplateAsync(Guid id, CancellationToken cancellationToken = default) =>
            Context.ReportTemplates.Include(x => x.Category).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        public Task<bool> TemplateNameExistsAsync(string name, Guid? excludeId, CancellationToken cancellationToken = default) =>
            Context.ReportTemplates.AnyAsync(x => x.Name == name && x.Id != excludeId, cancellationToken);

        public async Task AddTemplateAsync(ReportTemplate template, CancellationToken cancellationToken = default) =>
            await Context.ReportTemplates.AddAsync(template, cancellationToken);

        public async Task<(List<AuditLog> Rows, int Total)> SearchAuditAsync(
            string? text, string? module, DateTime? from, DateTime? to, int skip, int take, CancellationToken cancellationToken = default)
        {
            var query = Context.AuditLogs.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(text))
            {
                text = text.Trim();
                query = query.Where(x => x.Record.Contains(text) || x.UserName.Contains(text) || x.Details!.Contains(text));
            }
            if (module is not null) query = query.Where(x => x.Module == module);
            if (from is not null) query = query.Where(x => x.At >= from);
            if (to is not null) query = query.Where(x => x.At < to);

            var total = await query.CountAsync(cancellationToken);
            return (await query.OrderByDescending(x => x.Id).Skip(skip).Take(take).ToListAsync(cancellationToken), total);
        }
    }
}
