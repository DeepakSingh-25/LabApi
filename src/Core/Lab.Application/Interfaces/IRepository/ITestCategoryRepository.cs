using Lab.Domain.Entities;

namespace Lab.Application.Interfaces.IRepository
{
    // Company filter ApplicationDbContext khud lagata hai (ICompanyOwned)
    public interface ITestCategoryRepository : IRepository<TestCategory>
    {
        Task<(List<TestCategory> Rows, int Total)> SearchAsync(string? text, bool? isActive, int skip, int take, CancellationToken cancellationToken = default);
        // excludeId: edit ke time khud ki row ko mat gino
        Task<bool> CodeExistsAsync(string code, Guid? excludeId, CancellationToken cancellationToken = default);
        Task<bool> NameExistsAsync(string name, Guid? excludeId, CancellationToken cancellationToken = default);
    }
}
