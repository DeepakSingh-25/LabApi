using Lab.Application.Common.Validation;
using Lab.Application.Interfaces.IRepository;
using Lab.Application.Interfaces.IService;
using Lab.Domain.Common;
using MediatR;

namespace Lab.Application.Features.Lookups
{
    public enum LookupKind { Doctors, Tests, Packages, TestCategories, TestParameters, Suppliers, InventoryItems, StockBatches, Technicians }

    // Dropdown ki ek line. Jo us list ka hissa nahi, wo null rehta hai
    public record LookupDto(Guid Id, string Name)
    {
        public string? Code { get; init; }
        // Naam ke neeche: doctor ka hospital, parameter ka test, technician ka role
        public string? Hint { get; init; }
        public string? Unit { get; init; }
        // Test / package ka daam
        public decimal? Price { get; init; }
        // Item / batch mein bacha maal
        public decimal? Quantity { get; init; }
        public DateOnly? ExpiryDate { get; init; }
        public decimal? CriticalLow { get; init; }
        public decimal? CriticalHigh { get; init; }
        // Package ke tests
        public List<Guid>? TestIds { get; init; }
    }

    // Har dropdown ki list yahin se, ek page. Id: sirf wahi ek (edit form mein chuna hua naam dikhane ke liye), inactive ho tab bhi.
    // ParentId: parameters ka test, batches ka item. IncludeInactive: list ke filter ke liye
    public record LookupQuery(string? Text = null, Guid? Id = null, Guid? ParentId = null, bool IncludeInactive = false, int Skip = 0, int Take = 20)
        : IRequest<ApiResponse<DataGridResult<LookupDto>>>, IPagedQuery
    {
        // URL tay karta hai, body nahi: role usi se check hota hai
        [System.Text.Json.Serialization.JsonIgnore]
        public LookupKind Kind { get; init; }
    }

    public class LookupQueryValidator : PagedQueryValidator<LookupQuery>;

    public class LookupQueryHandler(ILookupRepository lookups, ICurrentUserService currentUser)
        : IRequestHandler<LookupQuery, ApiResponse<DataGridResult<LookupDto>>>
    {
        public async Task<ApiResponse<DataGridResult<LookupDto>>> Handle(LookupQuery request, CancellationToken cancellationToken)
        {
            if (currentUser.CompanyId is not { } companyId) return ApiResponse<DataGridResult<LookupDto>>.Success(new([], 0));
            var (rows, total) = await lookups.SearchAsync(request, companyId, cancellationToken);
            return ApiResponse<DataGridResult<LookupDto>>.Success(new(rows, total));
        }
    }
}
