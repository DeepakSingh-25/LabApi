using Lab.Domain.Entities;

namespace Lab.Application.Interfaces.IRepository
{
    public interface IUserRepository : IRepository<User>
    {
        // Email ('@' ho to) ya mobile se, Company include, TRACKED (login counters badalte hain)
        Task<User?> GetByLoginIdAsync(string loginId, CancellationToken cancellationToken = default);
        // Me ke liye — AsNoTracking + Company
        Task<User?> GetWithCompanyAsync(Guid id, CancellationToken cancellationToken = default);
        // Id se + Company, TRACKED (verify-otp user ko badalta hai)
        Task<User?> GetForUpdateWithCompanyAsync(Guid id, CancellationToken cancellationToken = default);
        Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default);
        Task<bool> MobileExistsAsync(string mobileNo, CancellationToken cancellationToken = default);
        // Ek company ke users, naam ke kram mein. User par company filter apne aap NAHI lagta (login se pehle company pata nahi)
        // User par company filter apne aap nahi lagta, isliye companyId dena zaroori hai
        Task<(List<User> Rows, int Total)> SearchAsync(
            Guid companyId, string? text, string? role, bool? isActive, int skip, int take, CancellationToken cancellationToken = default);
        // Har role mein kitne chalu log
        Task<Dictionary<string, int>> CountByRoleAsync(Guid companyId, CancellationToken cancellationToken = default);
        Task<List<User>> GetByCompanyAsync(Guid companyId, CancellationToken cancellationToken = default);
        Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    }
}
