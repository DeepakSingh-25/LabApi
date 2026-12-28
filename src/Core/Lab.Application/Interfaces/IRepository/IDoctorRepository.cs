using Lab.Domain.Entities;

namespace Lab.Application.Interfaces.IRepository
{
    // Company filter ApplicationDbContext khud lagata hai (ICompanyOwned)
    public interface IDoctorRepository : IRepository<Doctor>
    {
        // Naam ke kram mein
        Task<(List<Doctor> Rows, int Total)> SearchAsync(string? text, bool? isActive, int skip, int take, CancellationToken cancellationToken = default);
        Task<bool> ExistsAsync(string name, string mobileNo, Guid? excludeId, CancellationToken cancellationToken = default);
    }
}
