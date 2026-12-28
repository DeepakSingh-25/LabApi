using Lab.Application.Interfaces.IRepository;
using Lab.Domain.Entities;
using Lab.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Lab.Persistence.Repository
{
    public class PackageRepository(ApplicationDbContext context) : Repository<Package>(context), IPackageRepository
    {
        public Task<(List<Package> Rows, int Total)> SearchAsync(string? text, bool? isActive, int skip, int take, CancellationToken cancellationToken = default)
        {
            var query = Set.AsNoTracking();
            if (ListQueries.Term(text) is { } term)
                query = query.Where(x => x.Name.Contains(term) || x.Code.Contains(term) || x.Tests.Any(t => t.Name.Contains(term) || t.Code.Contains(term)));
            if (isActive is { } active) query = query.Where(x => x.IsActive == active);
            return query.OrderBy(x => x.Name).ThenBy(x => x.Id).Include(x => x.Tests).PageAsync(skip, take, cancellationToken);
        }

        public Task<Package?> GetWithTestsAsync(Guid id, CancellationToken cancellationToken = default) =>
            Set.Include(x => x.Tests).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        public Task<List<Package>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
            Set.Include(x => x.Tests).Where(x => ids.Contains(x.Id)).ToListAsync(cancellationToken);

        public Task<bool> CodeExistsAsync(string code, Guid? excludeId, CancellationToken cancellationToken = default) =>
            Set.AnyAsync(x => x.Code == code && x.Id != excludeId, cancellationToken);

        public Task<bool> NameExistsAsync(string name, Guid? excludeId, CancellationToken cancellationToken = default) =>
            Set.AnyAsync(x => x.Name == name && x.Id != excludeId, cancellationToken);

        public Task<int> CountWithTestAsync(Guid testId, CancellationToken cancellationToken = default) =>
            Set.CountAsync(x => x.Tests.Any(t => t.Id == testId), cancellationToken);
    }
}
