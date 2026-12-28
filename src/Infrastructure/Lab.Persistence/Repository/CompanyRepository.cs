using Lab.Application.Interfaces.IRepository;
using Lab.Domain.Entities;
using Lab.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Lab.Persistence.Repository
{
    public class CompanyRepository(ApplicationDbContext context) : Repository<Company>(context), ICompanyRepository
    {
        public Task<bool> LabinExistsAsync(string labin, CancellationToken cancellationToken = default) =>
            Set.AsNoTracking().AnyAsync(x => x.Labin == labin, cancellationToken);
    }
}
