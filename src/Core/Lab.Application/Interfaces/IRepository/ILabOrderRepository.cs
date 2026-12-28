using Lab.Domain.Entities;

namespace Lab.Application.Interfaces.IRepository
{
    // Company filter ApplicationDbContext khud lagata hai (ICompanyOwned)
    public interface ILabOrderRepository : IRepository<TestOrder>
    {
        // Patient, sample, technician, results ke saath. oldestFirst: pehle urgent, phir purana
        Task<(List<TestOrder> Rows, int Total)> SearchAsync(
            string? text, IReadOnlyCollection<string> statuses, bool oldestFirst, DateOnly? from, DateOnly? to, int skip, int take,
            CancellationToken cancellationToken = default);
        // Poori booking ke saath, badalne ke liye (tracked)
        Task<TestOrder?> GetFullAsync(Guid id, CancellationToken cancellationToken = default);
        // Ek tube ke saare tests, booking aur results ke saath (tracked)
        Task<List<TestOrder>> GetBySampleAsync(Guid sampleId, CancellationToken cancellationToken = default);
        Task<List<TestOrder>> GetApprovedAsync(Guid bookingId, CancellationToken cancellationToken = default);
        Task<(List<Retest> Rows, int Total)> SearchRetestsAsync(string? text, int skip, int take, CancellationToken cancellationToken = default);
        void Remove(TestResult result);
    }

    public interface ISampleRepository : IRepository<Sample>
    {
        Task<(List<Sample> Rows, int Total)> SearchAsync(
            string? text, string? status, int skip, int take, CancellationToken cancellationToken = default);
    }

    public interface ISettingsRepository : IRepository<LabSettings>
    {
        // Lab ne abhi kuch save nahi kiya to default values, bina database mein likhe
        Task<LabSettings> GetAsync(CancellationToken cancellationToken = default);
        // Badalne ke liye; row na ho to banata hai (tracked)
        Task<LabSettings> GetForUpdateAsync(CancellationToken cancellationToken = default);
        Task<(List<ReportTemplate> Rows, int Total)> SearchTemplatesAsync(string? text, int skip, int take, CancellationToken cancellationToken = default);
        Task<List<ReportTemplate>> GetTemplatesAsync(CancellationToken cancellationToken = default);
        Task<ReportTemplate?> GetTemplateAsync(Guid id, CancellationToken cancellationToken = default);
        Task<bool> TemplateNameExistsAsync(string name, Guid? excludeId, CancellationToken cancellationToken = default);
        Task AddTemplateAsync(ReportTemplate template, CancellationToken cancellationToken = default);
        Task<(List<AuditLog> Rows, int Total)> SearchAuditAsync(
            string? text, string? module, DateTime? from, DateTime? to, int skip, int take, CancellationToken cancellationToken = default);
    }
}
