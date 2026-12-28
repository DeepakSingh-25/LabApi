using Lab.Domain.Entities;

namespace Lab.Application.Interfaces.IRepository
{
    // Company filter ApplicationDbContext khud lagata hai (ICompanyOwned)
    public interface IPatientRepository : IRepository<Patient>
    {
        // Naye patient pehle. Text: naam, mobile ya PAT-1001
        Task<(List<Patient> Rows, int Total)> SearchAsync(
            string? text, bool? isActive, int skip, int take, CancellationToken cancellationToken = default);
        Task<Patient?> FindSameAsync(
            string firstName, string? lastName, string mobileNo, Guid? excludeId, CancellationToken cancellationToken = default);
        // Delete hue patients ke number bhi ginta hai
        Task<int> NextNumberAsync(CancellationToken cancellationToken = default);
    }
}
