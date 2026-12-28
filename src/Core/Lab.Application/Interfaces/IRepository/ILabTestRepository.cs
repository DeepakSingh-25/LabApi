using Lab.Domain.Entities;

namespace Lab.Application.Interfaces.IRepository
{
    // Company filter ApplicationDbContext khud lagata hai (ICompanyOwned)
    public interface ILabTestRepository : IRepository<LabTest>
    {
        // Category ke saath, naam ke kram mein
        Task<(List<LabTest> Rows, int Total)> SearchAsync(string? text, bool? isActive, Guid? categoryId, int skip, int take, CancellationToken cancellationToken = default);
        // Package mein jodne ke liye; jo nahi mila wo list mein nahi aata
        Task<List<LabTest>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);
        Task<bool> CodeExistsAsync(string code, Guid? excludeId, CancellationToken cancellationToken = default);
        Task<bool> NameExistsAsync(string name, Guid? excludeId, CancellationToken cancellationToken = default);
        Task<int> CountInCategoryAsync(Guid categoryId, CancellationToken cancellationToken = default);
        // CategoryId -> kitne test. Jisme test nahi, wo category yahan nahi aati
        Task<Dictionary<Guid, int>> CountByCategoryAsync(IReadOnlyCollection<Guid> categoryIds, CancellationToken cancellationToken = default);
    }
}
