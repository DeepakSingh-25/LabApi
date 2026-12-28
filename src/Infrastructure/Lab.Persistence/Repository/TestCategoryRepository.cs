using Lab.Application.Interfaces.IRepository;
using Lab.Domain.Entities;
using Lab.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Lab.Persistence.Repository
{
    public class TestCategoryRepository(ApplicationDbContext context) : Repository<TestCategory>(context), ITestCategoryRepository
    {
        public Task<(List<TestCategory> Rows, int Total)> SearchAsync(string? text, bool? isActive, int skip, int take, CancellationToken cancellationToken = default)
        {
            var query = Set.AsNoTracking();
            if (ListQueries.Term(text) is { } term)
                query = query.Where(x => x.Name.Contains(term) || x.Code.Contains(term) || x.Description!.Contains(term));
            if (isActive is { } active) query = query.Where(x => x.IsActive == active);
            return query.OrderBy(x => x.Name).ThenBy(x => x.Id).PageAsync(skip, take, cancellationToken);
        }

        public Task<bool> CodeExistsAsync(string code, Guid? excludeId, CancellationToken cancellationToken = default) =>
            Set.AnyAsync(x => x.Code == code && x.Id != excludeId, cancellationToken);

        public Task<bool> NameExistsAsync(string name, Guid? excludeId, CancellationToken cancellationToken = default) =>
            Set.AnyAsync(x => x.Name == name && x.Id != excludeId, cancellationToken);
    }
}
