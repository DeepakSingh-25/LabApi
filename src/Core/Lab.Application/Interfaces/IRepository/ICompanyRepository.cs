using Lab.Domain.Entities;

namespace Lab.Application.Interfaces.IRepository
{
    public interface ICompanyRepository : IRepository<Company>
    {
        Task<bool> LabinExistsAsync(string labin, CancellationToken cancellationToken = default);
    }
}
