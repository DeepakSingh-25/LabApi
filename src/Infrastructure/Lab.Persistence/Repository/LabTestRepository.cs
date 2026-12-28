using Lab.Application.Interfaces.IRepository;
using Lab.Domain.Entities;
using Lab.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Lab.Persistence.Repository
{
    public class LabTestRepository(ApplicationDbContext context) : Repository<LabTest>(context), ILabTestRepository
    {
        public Task<(List<LabTest> Rows, int Total)> SearchAsync(string? text, bool? isActive, Guid? categoryId, int skip, int take, CancellationToken cancellationToken = default)
        {
            var query = Set.AsNoTracking();
            if (ListQueries.Term(text) is { } term)
                query = query.Where(x => x.Name.Contains(term) || x.Code.Contains(term) || x.Category!.Name.Contains(term) || x.SampleType.Contains(term));
            if (isActive is { } active) query = query.Where(x => x.IsActive == active);
            if (categoryId is { } category) query = query.Where(x => x.CategoryId == category);
            return query.OrderBy(x => x.Name).ThenBy(x => x.Id).Include(x => x.Category).PageAsync(skip, take, cancellationToken);
        }

        public Task<List<LabTest>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
            Set.Where(x => ids.Contains(x.Id)).ToListAsync(cancellationToken);

        public Task<bool> CodeExistsAsync(string code, Guid? excludeId, CancellationToken cancellationToken = default) =>
            Set.AnyAsync(x => x.Code == code && x.Id != excludeId, cancellationToken);

        public Task<bool> NameExistsAsync(string name, Guid? excludeId, CancellationToken cancellationToken = default) =>
            Set.AnyAsync(x => x.Name == name && x.Id != excludeId, cancellationToken);

        public Task<int> CountInCategoryAsync(Guid categoryId, CancellationToken cancellationToken = default) =>
            Set.CountAsync(x => x.CategoryId == categoryId, cancellationToken);

        public Task<Dictionary<Guid, int>> CountByCategoryAsync(IReadOnlyCollection<Guid> categoryIds, CancellationToken cancellationToken = default) =>
            Set.Where(x => categoryIds.Contains(x.CategoryId)).GroupBy(x => x.CategoryId)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count, cancellationToken);
    }
}
