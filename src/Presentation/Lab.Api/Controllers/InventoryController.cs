using Lab.Application.Features.Inventory;
using Lab.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lab.Api.Controllers
{
    [Authorize(Policy = Policies.Inventory)]
    public class InventoryController : BaseController
    {
        [HttpPost("items/search")]
        public async Task<IActionResult> Items([FromBody] SearchInventoryItemsQuery query, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(query, cancellationToken));

        [HttpPost("items")]
        public async Task<IActionResult> AddItem([FromBody] SaveInventoryItemCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command with { Id = null }, cancellationToken));

        [HttpPut("items/{id:guid}")]
        public async Task<IActionResult> UpdateItem(Guid id, [FromBody] SaveInventoryItemCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command with { Id = id }, cancellationToken));

        [HttpDelete("items/{id:guid}")]
        public async Task<IActionResult> DeleteItem(Guid id, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(new DeleteInventoryItemCommand(id), cancellationToken));

        [HttpPost("suppliers/search")]
        public async Task<IActionResult> Suppliers([FromBody] SearchSuppliersQuery query, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(query, cancellationToken));

        [HttpPost("suppliers")]
        public async Task<IActionResult> AddSupplier([FromBody] SaveSupplierCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command with { Id = null }, cancellationToken));

        [HttpPut("suppliers/{id:guid}")]
        public async Task<IActionResult> UpdateSupplier(Guid id, [FromBody] SaveSupplierCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command with { Id = id }, cancellationToken));

        [HttpDelete("suppliers/{id:guid}")]
        public async Task<IActionResult> DeleteSupplier(Guid id, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(new DeleteSupplierCommand(id), cancellationToken));

        // POST api/inventory/batches/search — jisme maal bacha hai, expiry ke saath
        [HttpPost("batches/search")]
        public async Task<IActionResult> Batches([FromBody] SearchStockBatchesQuery query, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(query, cancellationToken));

        [HttpPost("movements/search")]
        public async Task<IActionResult> Movements([FromBody] SearchMovementsQuery query, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(query, cancellationToken));

        [HttpPost("movements")]
        public async Task<IActionResult> AddMovement([FromBody] AddMovementCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command, cancellationToken));

        [HttpPost("purchase-orders/search")]
        public async Task<IActionResult> PurchaseOrders([FromBody] SearchPurchaseOrdersQuery query, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(query, cancellationToken));

        [HttpPost("purchase-orders")]
        public async Task<IActionResult> AddPurchaseOrder([FromBody] AddPurchaseOrderCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command, cancellationToken));

        [HttpPost("purchase-orders/{id:guid}/receive")]
        public async Task<IActionResult> Receive(Guid id, [FromBody] ReceivePurchaseOrderCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command with { Id = id }, cancellationToken));

        [HttpPost("purchase-orders/{id:guid}/cancel")]
        public async Task<IActionResult> CancelPurchaseOrder(Guid id, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(new CancelPurchaseOrderCommand(id), cancellationToken));
    }
}
