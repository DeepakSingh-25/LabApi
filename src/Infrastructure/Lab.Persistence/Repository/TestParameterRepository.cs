using Lab.Application.Interfaces.IRepository;
using Lab.Domain.Entities;
using Lab.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Lab.Persistence.Repository
{
    public class TestParameterRepository(ApplicationDbContext context) : Repository<TestParameter>(context), ITestParameterRepository
    {
        public Task<(List<TestParameter> Rows, int Total)> SearchAsync(ParameterSearch search, CancellationToken cancellationToken = default)
        {
            var query = Set.AsNoTracking();
            if (ListQueries.Term(search.Text) is { } term)
                query = query.Where(x => x.Name.Contains(term) || x.Test!.Name.Contains(term) || x.Test.Code.Contains(term) || x.Unit!.Contains(term));
            if (search.IsActive is { } active) query = query.Where(x => x.IsActive == active);
            if (search.TestId is { } testId) query = query.Where(x => x.TestId == testId);
            if (search.ParameterId is { } id) query = query.Where(x => x.Id == id);
            if (search.WithoutRange) query = query.Where(x => !Context.ReferenceRanges.Any(r => r.ParameterId == x.Id));
            // Ek test ke parameters saath rehte hain, jis kram mein jode gaye
            return query.OrderBy(x => x.Test!.Name).ThenBy(x => x.TestId).ThenBy(x => x.CreatedOn).ThenBy(x => x.Id)
                .Include(x => x.Test).ThenInclude(x => x!.Category).PageAsync(search.Skip, search.Take, cancellationToken);
        }

        public Task<List<TestParameter>> GetByTestAsync(Guid testId, CancellationToken cancellationToken = default) =>
            Set.Where(x => x.TestId == testId).OrderBy(x => x.CreatedOn).ThenBy(x => x.Id).ToListAsync(cancellationToken);

        public Task<bool> NameExistsAsync(Guid testId, string name, Guid? excludeId, CancellationToken cancellationToken = default) =>
            Set.AnyAsync(x => x.TestId == testId && x.Name == name && x.Id != excludeId, cancellationToken);

        public Task<int> CountInTestAsync(Guid testId, CancellationToken cancellationToken = default) =>
            Set.CountAsync(x => x.TestId == testId, cancellationToken);

        public Task<Dictionary<Guid, int>> CountByTestAsync(IReadOnlyCollection<Guid> testIds, CancellationToken cancellationToken = default) =>
            Set.Where(x => testIds.Contains(x.TestId)).GroupBy(x => x.TestId)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count, cancellationToken);
    }
}
