using Lab.Application.Features.Laboratory;
using Lab.Application.Features.Lookups;
using Lab.Application.Interfaces.IRepository;
using Lab.Domain.Common;
using Lab.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace Lab.Persistence.Repository
{
    public class LookupRepository(ApplicationDbContext context) : ILookupRepository
    {
        public Task<(List<LookupDto> Rows, int Total)> SearchAsync(LookupQuery query, Guid companyId, CancellationToken cancellationToken = default)
        {
            var id = query.Id;
            // Ek khaas id maangi ho to search aur active ka filter nahi lagta
            var term = id is null ? ListQueries.Term(query.Text) : null;
            var all = id is not null || query.IncludeInactive;
            var parent = id is null ? query.ParentId : null;

            var found = query.Kind switch
            {
                LookupKind.Doctors => Of(context.Doctors, id)
                    .Where(x => (all || x.IsActive) && (term == null || x.Name.Contains(term) || x.Hospital!.Contains(term) || x.Specialization.Contains(term)))
                    .OrderBy(x => x.Name).ThenBy(x => x.Id)
                    .Select(x => new LookupDto(x.Id, x.Name) { Hint = x.Hospital }),

                LookupKind.Tests => Of(context.LabTests, id)
                    .Where(x => (all || x.IsActive) && (term == null || x.Name.Contains(term) || x.Code.Contains(term)))
                    .OrderBy(x => x.Name).ThenBy(x => x.Id)
                    .Select(x => new LookupDto(x.Id, x.Name) { Code = x.Code, Hint = x.SampleType, Price = x.Price }),

                // Jis package ka koi test band ho chuka, wo booking mein nahi bikta
                LookupKind.Packages => Of(context.Packages, id)
                    .Where(x => (all || (x.IsActive && x.Tests.All(t => t.IsActive))) && (term == null || x.Name.Contains(term) || x.Code.Contains(term)))
                    .OrderBy(x => x.Name).ThenBy(x => x.Id)
                    .Select(x => new LookupDto(x.Id, x.Name) { Code = x.Code, Price = x.Price, TestIds = x.Tests.Select(t => t.Id).ToList() }),

                LookupKind.TestCategories => Of(context.TestCategories, id)
                    .Where(x => (all || x.IsActive) && (term == null || x.Name.Contains(term) || x.Code.Contains(term)))
                    .OrderBy(x => x.Name).ThenBy(x => x.Id)
                    .Select(x => new LookupDto(x.Id, x.Name) { Code = x.Code }),

                LookupKind.TestParameters => Of(context.TestParameters, id)
                    .Where(x => (all || x.IsActive) && (parent == null || x.TestId == parent)
                        && (term == null || x.Name.Contains(term) || x.Test!.Name.Contains(term)))
                    .OrderBy(x => x.Test!.Name).ThenBy(x => x.TestId).ThenBy(x => x.CreatedOn).ThenBy(x => x.Id)
                    .Select(x => new LookupDto(x.Id, x.Name)
                    {
                        Hint = x.Test!.Name, Unit = x.Unit, CriticalLow = x.CriticalLow, CriticalHigh = x.CriticalHigh
                    }),

                LookupKind.Suppliers => Of(context.Suppliers, id)
                    .Where(x => (all || x.IsActive) && (term == null || x.Name.Contains(term) || x.ContactPerson.Contains(term)))
                    .OrderBy(x => x.Name).ThenBy(x => x.Id)
                    .Select(x => new LookupDto(x.Id, x.Name) { Hint = x.ContactPerson }),

                LookupKind.InventoryItems => Of(context.InventoryItems, id)
                    .Where(x => (all || x.IsActive) && (term == null || x.Name.Contains(term) || x.Code.Contains(term)))
                    .OrderBy(x => x.Name).ThenBy(x => x.Id)
                    .Select(x => new LookupDto(x.Id, x.Name) { Code = x.Code, Unit = x.Unit, Quantity = x.Batches.Sum(b => b.Quantity) }),

                // Jo pehle expire hoga wo pehle nikalna chahiye
                LookupKind.StockBatches => Of(context.StockBatches, id)
                    .Where(x => (id != null || x.Quantity > 0) && (parent == null || x.ItemId == parent) && (term == null || x.BatchNumber.Contains(term)))
                    .OrderBy(x => x.ExpiryDate == null).ThenBy(x => x.ExpiryDate).ThenBy(x => x.Id)
                    .Select(x => new LookupDto(x.Id, x.BatchNumber) { Unit = x.Item!.Unit, Quantity = x.Quantity, ExpiryDate = x.ExpiryDate }),

                LookupKind.Technicians => Of(context.Users, id)
                    .Where(x => x.CompanyId == companyId && (all || x.IsActive) && TechnicianRules.CanTest.Contains(x.Role)
                        && (term == null || x.FullName.Contains(term)))
                    .OrderBy(x => x.FullName).ThenBy(x => x.Id)
                    .Select(x => new LookupDto(x.Id, x.FullName) { Hint = x.Role }),

                _ => throw new ArgumentOutOfRangeException(nameof(query), query.Kind, null)
            };
            return found.PageAsync(query.Skip, query.Take, cancellationToken);
        }

        private static IQueryable<T> Of<T>(DbSet<T> set, Guid? id) where T : BaseEntity =>
            id is null ? set.AsNoTracking() : set.AsNoTracking().Where(x => x.Id == id);
    }
}
