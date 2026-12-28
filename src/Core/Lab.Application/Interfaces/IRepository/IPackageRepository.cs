using Lab.Domain.Entities;

namespace Lab.Application.Interfaces.IRepository
{
    // Company filter ApplicationDbContext khud lagata hai (ICompanyOwned)
    public interface IPackageRepository : IRepository<Package>
    {
        // Tests ke saath, naam ke kram mein
        Task<(List<Package> Rows, int Total)> SearchAsync(string? text, bool? isActive, int skip, int take, CancellationToken cancellationToken = default);
        // Edit ke liye: tests bhi track hote hain
        Task<Package?> GetWithTestsAsync(Guid id, CancellationToken cancellationToken = default);
        // Booking ke liye, tests ke saath; jo nahi mila wo list mein nahi aata
        Task<List<Package>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);
        Task<bool> CodeExistsAsync(string code, Guid? excludeId, CancellationToken cancellationToken = default);
        Task<bool> NameExistsAsync(string name, Guid? excludeId, CancellationToken cancellationToken = default);
        Task<int> CountWithTestAsync(Guid testId, CancellationToken cancellationToken = default);
    }
}
