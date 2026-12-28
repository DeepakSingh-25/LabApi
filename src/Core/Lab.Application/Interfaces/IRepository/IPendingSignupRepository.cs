using Lab.Domain.Entities;

namespace Lab.Application.Interfaces.IRepository
{
    public interface IPendingSignupRepository : IRepository<PendingSignup>
    {
        // Id se, kisi bhi state mein, TRACKED
        Task<PendingSignup?> GetForUpdateAsync(Guid id, CancellationToken cancellationToken = default);
        // Email ya mobile ka chalu (unconsumed) signup, sabse naya, TRACKED
        Task<PendingSignup?> GetOpenAsync(string loginId, CancellationToken cancellationToken = default);
        // Resend cooldown: is email ka sabse naya CreatedOn (nahi to null)
        Task<DateTime?> GetLatestCreatedOnAsync(string email, CancellationToken cancellationToken = default);
        // Resend hourly cap
        Task<int> CountCreatedSinceAsync(string email, DateTime since, CancellationToken cancellationToken = default);
    }
}
