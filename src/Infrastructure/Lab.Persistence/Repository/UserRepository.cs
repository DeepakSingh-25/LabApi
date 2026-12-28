using Lab.Application.Interfaces.IRepository;
using Lab.Domain.Entities;
using Lab.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Lab.Persistence.Repository
{
    public class UserRepository(ApplicationDbContext context) : Repository<User>(context), IUserRepository
    {
        public Task<User?> GetByLoginIdAsync(string loginId, CancellationToken cancellationToken = default)
        {
            var query = Set.Include(x => x.Company);
            return loginId.Contains('@')
                ? query.FirstOrDefaultAsync(x => x.Email == loginId.ToLower(), cancellationToken)
                : query.FirstOrDefaultAsync(x => x.MobileNo == loginId, cancellationToken);
        }

        public Task<User?> GetWithCompanyAsync(Guid id, CancellationToken cancellationToken = default) =>
            Set.AsNoTracking().Include(x => x.Company).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        public Task<User?> GetForUpdateWithCompanyAsync(Guid id, CancellationToken cancellationToken = default) =>
            Set.Include(x => x.Company).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default) =>
            Set.AsNoTracking().AnyAsync(x => x.Email == email.ToLower(), cancellationToken);

        public Task<bool> MobileExistsAsync(string mobileNo, CancellationToken cancellationToken = default) =>
            Set.AsNoTracking().AnyAsync(x => x.MobileNo == mobileNo, cancellationToken);

        public Task<(List<User> Rows, int Total)> SearchAsync(
            Guid companyId, string? text, string? role, bool? isActive, int skip, int take, CancellationToken cancellationToken = default)
        {
            var query = Set.AsNoTracking().Where(x => x.CompanyId == companyId);
            if (ListQueries.Term(text) is { } term)
            {
                var phone = ListQueries.Phone(term);
                query = query.Where(x => x.FullName.Contains(term) || x.Email.Contains(term) || x.MobileNo!.Contains(phone));
            }
            if (role is not null) query = query.Where(x => x.Role == role);
            if (isActive is { } active) query = query.Where(x => x.IsActive == active);
            return query.OrderBy(x => x.FullName).ThenBy(x => x.Id).PageAsync(skip, take, cancellationToken);
        }

        public Task<Dictionary<string, int>> CountByRoleAsync(Guid companyId, CancellationToken cancellationToken = default) =>
            Set.Where(x => x.CompanyId == companyId && x.IsActive).GroupBy(x => x.Role)
                .Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, cancellationToken);

        public Task<List<User>> GetByCompanyAsync(Guid companyId, CancellationToken cancellationToken = default) =>
            Set.AsNoTracking().Where(x => x.CompanyId == companyId).OrderBy(x => x.FullName).ToListAsync(cancellationToken);

        public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default) =>
            Set.FirstOrDefaultAsync(x => x.Email == email, cancellationToken);
    }
}
