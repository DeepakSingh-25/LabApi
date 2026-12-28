using Lab.Application.Features.Lookups;
using Lab.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lab.Api.Controllers
{
    // Har dropdown ki list, search aur paging ke saath. Role wahi jo us form ya page ko khol sakte hain
    public class LookupsController : BaseController
    {
        // POST api/lookups/doctors
        [HttpPost("doctors")]
        [Authorize(Policy = Policies.DoctorsView)]
        public Task<IActionResult> Doctors([FromBody] LookupQuery query, CancellationToken cancellationToken)
            => FindAsync(LookupKind.Doctors, query, cancellationToken);

        // Booking form ke liye reception bhi
        [HttpPost("tests")]
        [Authorize(Policy = Policies.TestsLookup)]
        public Task<IActionResult> Tests([FromBody] LookupQuery query, CancellationToken cancellationToken)
            => FindAsync(LookupKind.Tests, query, cancellationToken);

        [HttpPost("packages")]
        [Authorize(Policy = Policies.PackagesView)]
        public Task<IActionResult> Packages([FromBody] LookupQuery query, CancellationToken cancellationToken)
            => FindAsync(LookupKind.Packages, query, cancellationToken);

        [HttpPost("test-categories")]
        [Authorize(Policy = Policies.TestsView)]
        public Task<IActionResult> TestCategories([FromBody] LookupQuery query, CancellationToken cancellationToken)
            => FindAsync(LookupKind.TestCategories, query, cancellationToken);

        // parentId = test
        [HttpPost("test-parameters")]
        [Authorize(Policy = Policies.TestsView)]
        public Task<IActionResult> TestParameters([FromBody] LookupQuery query, CancellationToken cancellationToken)
            => FindAsync(LookupKind.TestParameters, query, cancellationToken);

        [HttpPost("suppliers")]
        [Authorize(Policy = Policies.Inventory)]
        public Task<IActionResult> Suppliers([FromBody] LookupQuery query, CancellationToken cancellationToken)
            => FindAsync(LookupKind.Suppliers, query, cancellationToken);

        [HttpPost("inventory-items")]
        [Authorize(Policy = Policies.Inventory)]
        public Task<IActionResult> InventoryItems([FromBody] LookupQuery query, CancellationToken cancellationToken)
            => FindAsync(LookupKind.InventoryItems, query, cancellationToken);

        // parentId = item
        [HttpPost("stock-batches")]
        [Authorize(Policy = Policies.Inventory)]
        public Task<IActionResult> StockBatches([FromBody] LookupQuery query, CancellationToken cancellationToken)
            => FindAsync(LookupKind.StockBatches, query, cancellationToken);

        [HttpPost("technicians")]
        [Authorize(Policy = Policies.Laboratory)]
        public Task<IActionResult> Technicians([FromBody] LookupQuery query, CancellationToken cancellationToken)
            => FindAsync(LookupKind.Technicians, query, cancellationToken);

        private async Task<IActionResult> FindAsync(LookupKind kind, LookupQuery query, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(query with { Kind = kind }, cancellationToken));
    }
}
