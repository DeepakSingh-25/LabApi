using Lab.Application.Interfaces.IRepository;
using Lab.Domain.Entities;
using Lab.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Lab.Persistence.Repository
{
    public class ReferenceRangeRepository(ApplicationDbContext context) : Repository<ReferenceRange>(context), IReferenceRangeRepository
    {
        public Task<List<ReferenceRange>> GetByParametersAsync(IReadOnlyCollection<Guid> parameterIds, CancellationToken cancellationToken = default) =>
            Set.Where(x => parameterIds.Contains(x.ParameterId)).ToListAsync(cancellationToken);

        public Task<int> CountInParameterAsync(Guid parameterId, CancellationToken cancellationToken = default) =>
            Set.CountAsync(x => x.ParameterId == parameterId, cancellationToken);

        public Task<Dictionary<Guid, int>> CountByParameterAsync(IReadOnlyCollection<Guid> parameterIds, CancellationToken cancellationToken = default) =>
            Set.Where(x => parameterIds.Contains(x.ParameterId)).GroupBy(x => x.ParameterId)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count, cancellationToken);
    }
}
