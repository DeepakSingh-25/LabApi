using Lab.Application.Interfaces.IRepository;
using Lab.Domain.Entities;
using Lab.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Lab.Persistence.Repository
{
    public class DoctorRepository(ApplicationDbContext context) : Repository<Doctor>(context), IDoctorRepository
    {
        public Task<(List<Doctor> Rows, int Total)> SearchAsync(string? text, bool? isActive, int skip, int take, CancellationToken cancellationToken = default)
        {
            var query = Set.AsNoTracking();
            if (ListQueries.Term(text) is { } term)
            {
                // Naam bina "Dr." ke save hota hai
                if (term.StartsWith("Dr.", StringComparison.OrdinalIgnoreCase) && term.Length > 3) term = term[3..].Trim();
                var phone = ListQueries.Phone(term);
                query = query.Where(x => x.Name.Contains(term) || x.Specialization.Contains(term) || x.Hospital!.Contains(term) || x.MobileNo.Contains(phone));
            }
            if (isActive is { } active) query = query.Where(x => x.IsActive == active);
            return query.OrderBy(x => x.Name).ThenBy(x => x.Id).PageAsync(skip, take, cancellationToken);
        }

        public Task<bool> ExistsAsync(string name, string mobileNo, Guid? excludeId, CancellationToken cancellationToken = default) =>
            Set.AnyAsync(x => x.MobileNo == mobileNo && x.Name == name && x.Id != excludeId, cancellationToken);
    }
}
