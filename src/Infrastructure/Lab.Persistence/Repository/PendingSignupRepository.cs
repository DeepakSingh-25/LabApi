using Lab.Application.Interfaces.IRepository;
using Lab.Domain.Entities;
using Lab.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Lab.Persistence.Repository
{
    public class PendingSignupRepository(ApplicationDbContext context) : Repository<PendingSignup>(context), IPendingSignupRepository
    {
        public Task<PendingSignup?> GetForUpdateAsync(Guid id, CancellationToken cancellationToken = default) =>
            Set.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        public Task<PendingSignup?> GetOpenAsync(string loginId, CancellationToken cancellationToken = default)
        {
            var open = Set.Where(x => x.ConsumedOn == null);
            open = loginId.Contains('@') ? open.Where(x => x.Email == loginId) : open.Where(x => x.MobileNo == loginId);
            return open.OrderByDescending(x => x.CreatedOn).FirstOrDefaultAsync(cancellationToken);
        }

        public Task<DateTime?> GetLatestCreatedOnAsync(string email, CancellationToken cancellationToken = default) =>
            Set.AsNoTracking()
                .Where(x => x.Email == email)
                .OrderByDescending(x => x.CreatedOn)
                .Select(x => (DateTime?)x.CreatedOn)
                .FirstOrDefaultAsync(cancellationToken);

        public Task<int> CountCreatedSinceAsync(string email, DateTime since, CancellationToken cancellationToken = default) =>
            Set.AsNoTracking().CountAsync(x => x.Email == email && x.CreatedOn >= since, cancellationToken);
    }
}
