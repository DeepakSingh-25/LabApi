using Lab.Domain.Entities;

namespace Lab.Application.Interfaces.IRepository
{
    // Company filter ApplicationDbContext khud lagata hai (ICompanyOwned)
    public interface IReferenceRangeRepository : IRepository<ReferenceRange>
    {
        // In parameters ki saari ranges, badalne ke liye (tracked)
        Task<List<ReferenceRange>> GetByParametersAsync(IReadOnlyCollection<Guid> parameterIds, CancellationToken cancellationToken = default);
        Task<int> CountInParameterAsync(Guid parameterId, CancellationToken cancellationToken = default);
        // ParameterId -> kitni range. Jiski range nahi, wo parameter yahan nahi aata
        Task<Dictionary<Guid, int>> CountByParameterAsync(IReadOnlyCollection<Guid> parameterIds, CancellationToken cancellationToken = default);
    }
}
