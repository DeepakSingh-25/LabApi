using Lab.Domain.Entities;

namespace Lab.Application.Interfaces.IRepository
{
    // Company filter ApplicationDbContext khud lagata hai (ICompanyOwned)
    // WithoutRange: sirf wo jinki normal range abhi nahi bani
    public record ParameterSearch(string? Text, bool? IsActive, Guid? TestId, Guid? ParameterId, bool WithoutRange, int Skip, int Take);

    public interface ITestParameterRepository : IRepository<TestParameter>
    {
        // Test ke saath; test ke naam se, phir jis kram mein add hue
        // Test aur uski Category saath mein aati hai
        Task<(List<TestParameter> Rows, int Total)> SearchAsync(ParameterSearch search, CancellationToken cancellationToken = default);
        // Ek test ke saare parameters, badalne ke liye (tracked)
        Task<List<TestParameter>> GetByTestAsync(Guid testId, CancellationToken cancellationToken = default);
        Task<bool> NameExistsAsync(Guid testId, string name, Guid? excludeId, CancellationToken cancellationToken = default);
        Task<int> CountInTestAsync(Guid testId, CancellationToken cancellationToken = default);
        // TestId -> kitne parameter. Jisme parameter nahi, wo test yahan nahi aata
        Task<Dictionary<Guid, int>> CountByTestAsync(IReadOnlyCollection<Guid> testIds, CancellationToken cancellationToken = default);
    }
}
