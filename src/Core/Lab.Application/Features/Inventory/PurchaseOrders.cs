using FluentValidation;
using Lab.Application.Common;
using Lab.Application.Common.Exceptions;
using Lab.Application.Common.Validation;
using Lab.Application.Interfaces.IContext;
using Lab.Application.Interfaces.IRepository;
using Lab.Application.Interfaces.IService;
using Lab.Domain.Common;
using Lab.Domain.Constants;
using Lab.Domain.Entities;
using MediatR;
using System.Net;

namespace Lab.Application.Features.Inventory
{
    public record PurchaseLineDto(Guid Id, Guid ItemId, string ItemCode, string ItemName, string Unit, decimal Quantity, decimal UnitCost, decimal Received);

    public record PurchaseOrderDto(
        Guid Id, string Code, Guid SupplierId, string SupplierName, DateOnly OrderDate, DateOnly? ExpectedDate, string Status, string? Notes,
        decimal Total, List<PurchaseLineDto> Lines)
    {
        // Supplier, Lines aur unke Item saath mein load hone chahiye
        public static PurchaseOrderDto From(PurchaseOrder x) => new(
            x.Id, x.Code, x.SupplierId, x.Supplier!.Name, x.OrderDate, x.ExpectedDate, x.Status, x.Notes, x.Total,
            [.. x.Lines.OrderBy(l => l.Item!.Name).Select(l => new PurchaseLineDto(
                l.Id, l.ItemId, l.Item!.Code, l.Item.Name, l.Item.Unit, l.Quantity, l.UnitCost, l.Received))]);
    }

    public record SearchPurchaseOrdersQuery(string? Text, string? Status, int Skip = 0, int Take = 30)
        : IRequest<ApiResponse<DataGridResult<PurchaseOrderDto>>>, IPagedQuery;

    public class SearchPurchaseOrdersQueryValidator : PagedQueryValidator<SearchPurchaseOrdersQuery>
    {
        public SearchPurchaseOrdersQueryValidator() =>
            RuleFor(x => x.Status).Must(s => s is null || PurchaseStatuses.All.Contains(s)).WithMessage("Select a valid Status");
    }

    public class SearchPurchaseOrdersQueryHandler(IPurchaseOrderRepository orders)
        : IRequestHandler<SearchPurchaseOrdersQuery, ApiResponse<DataGridResult<PurchaseOrderDto>>>
    {
        public async Task<ApiResponse<DataGridResult<PurchaseOrderDto>>> Handle(SearchPurchaseOrdersQuery request, CancellationToken cancellationToken)
        {
            var (rows, total) = await orders.SearchAsync(request.Text, request.Status, request.Skip, request.Take, cancellationToken);
            return ApiResponse<DataGridResult<PurchaseOrderDto>>.Success(new([.. rows.Select(PurchaseOrderDto.From)], total));
        }
    }

    public record PurchaseLineInput(Guid? ItemId, decimal? Quantity, decimal? UnitCost);

    public record AddPurchaseOrderCommand(
        Guid? SupplierId, DateOnly? OrderDate, DateOnly? ExpectedDate, string? Notes, List<PurchaseLineInput>? Lines)
        : IRequest<ApiResponse<PurchaseOrderDto>>
    {
        public string? Notes { get; init; } = InventoryRules.TrimOrNull(Notes);
        public List<PurchaseLineInput> Lines { get; init; } = Lines ?? [];
    }

    public class AddPurchaseOrderCommandValidator : AbstractValidator<AddPurchaseOrderCommand>
    {
        public AddPurchaseOrderCommandValidator(TimeProvider clock)
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(x => x.SupplierId).NotEmpty().WithMessage("Select a supplier");
            RuleFor(x => x.OrderDate).NotNull().WithMessage("Order Date is required")
                .Must(d => d <= clock.Today()).WithMessage("Order Date can't be in the future");
            RuleFor(x => x.ExpectedDate).Must((x, d) => d is null || d >= x.OrderDate).WithMessage("Expected Delivery can't be before the Order Date");
            RuleFor(x => x.Notes).MaximumLength(500).WithMessage("Notes must be 500 characters or fewer");
            RuleFor(x => x.Lines).Must(l => l.Count is > 0 and <= 100).WithMessage("Add from 1 to 100 items")
                .Must(l => l.TrueForAll(x => x.ItemId is not null)).WithMessage("Select an item on every line")
                .Must(l => l.DistinctBy(x => x.ItemId).Count() == l.Count).WithMessage("Each item can be on only one line")
                .Must(l => l.TrueForAll(x => x.Quantity > 0 && InventoryRules.IsQuantity(x.Quantity))).WithMessage("Quantity must be more than 0, with at most 2 decimal places")
                .Must(l => l.TrueForAll(x => InventoryRules.IsQuantity(x.UnitCost))).WithMessage("Unit Cost must be 0 or more, with at most 2 decimal places");
        }
    }

    public class AddPurchaseOrderCommandHandler(
        ICurrentUserService currentUser, IPurchaseOrderRepository orders, ISupplierRepository suppliers, IInventoryRepository inventory, IUnitOfWork unitOfWork)
        : IRequestHandler<AddPurchaseOrderCommand, ApiResponse<PurchaseOrderDto>>
    {
        private const int MaxNumberAttempts = 5;

        public async Task<ApiResponse<PurchaseOrderDto>> Handle(AddPurchaseOrderCommand request, CancellationToken cancellationToken)
        {
            if (currentUser.CompanyId is null) return Fail("Company not linked. Please contact support.", HttpStatusCode.Conflict);
            var supplier = await suppliers.GetByIdAsync(request.SupplierId!.Value, cancellationToken);
            if (supplier is not { IsActive: true }) return Fail("This supplier is not available. Select another one.", HttpStatusCode.BadRequest);

            var order = new PurchaseOrder
            {
                SupplierId = supplier.Id, OrderDate = request.OrderDate!.Value, ExpectedDate = request.ExpectedDate, Notes = request.Notes
            };
            foreach (var line in request.Lines)
            {
                var item = await inventory.GetByIdAsync(line.ItemId!.Value, cancellationToken);
                if (item is not { IsActive: true }) return Fail("A selected item is not available. Reload the page and select again.", HttpStatusCode.BadRequest);
                order.Lines.Add(new PurchaseLine { PurchaseOrderId = order.Id, ItemId = item.Id, Item = item, Quantity = line.Quantity!.Value, UnitCost = line.UnitCost!.Value });
            }
            order.Total = decimal.Round(order.Lines.Sum(x => x.Quantity * x.UnitCost), 2, MidpointRounding.AwayFromZero);
            order.Number = await orders.NextNumberAsync(cancellationToken);
            await orders.AddAsync(order, cancellationToken);
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    await unitOfWork.SaveChangesAsync(cancellationToken);
                    break;
                }
                catch (DuplicateKeyException ex) when (ex.IndexName is DbIndexes.PurchaseNumber && attempt < MaxNumberAttempts)
                {
                    order.Number = await orders.NextNumberAsync(cancellationToken);
                }
            }
            order.Supplier = supplier;
            return ApiResponse<PurchaseOrderDto>.Success(PurchaseOrderDto.From(order), "Purchase order added.", HttpStatusCode.Created);
        }

        private static ApiResponse<PurchaseOrderDto> Fail(string error, HttpStatusCode code) => ApiResponse<PurchaseOrderDto>.Fail(error, code);
    }

    // Maal aaya: har line ka batch aur expiry; stock apne aap badhta hai
    public record ReceiveLineInput(Guid LineId, decimal? Quantity, string BatchNumber, DateOnly? ExpiryDate)
    {
        public string BatchNumber { get; init; } = (BatchNumber ?? "").Trim().ToUpperInvariant();
    }

    public record ReceivePurchaseOrderCommand(DateOnly? ReceivedOn, List<ReceiveLineInput>? Lines) : IRequest<ApiResponse<PurchaseOrderDto>>
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public Guid Id { get; init; }
        public List<ReceiveLineInput> Lines { get; init; } = Lines ?? [];
    }

    public class ReceivePurchaseOrderCommandValidator : AbstractValidator<ReceivePurchaseOrderCommand>
    {
        public ReceivePurchaseOrderCommandValidator(TimeProvider clock)
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(x => x.ReceivedOn).NotNull().WithMessage("Date is required").Must(d => d <= clock.Today()).WithMessage("The date can't be in the future");
            RuleFor(x => x.Lines).Must(l => l.Count > 0).WithMessage("Enter the quantity received for at least one item")
                .Must(l => l.DistinctBy(x => x.LineId).Count() == l.Count).WithMessage("Each item can be on only one line")
                .Must(l => l.TrueForAll(x => x.Quantity > 0 && InventoryRules.IsQuantity(x.Quantity))).WithMessage("Quantity must be more than 0, with at most 2 decimal places")
                .Must(l => l.TrueForAll(x => x.BatchNumber.Length is > 0 and <= 50)).WithMessage("Batch Number is required, up to 50 characters");
        }
    }

    public class ReceivePurchaseOrderCommandHandler(IPurchaseOrderRepository orders, IInventoryRepository inventory, IUnitOfWork unitOfWork)
        : IRequestHandler<ReceivePurchaseOrderCommand, ApiResponse<PurchaseOrderDto>>
    {
        public async Task<ApiResponse<PurchaseOrderDto>> Handle(ReceivePurchaseOrderCommand request, CancellationToken cancellationToken)
        {
            var order = await orders.GetFullAsync(request.Id, cancellationToken);
            if (order is null) return Fail("Purchase order not found.", HttpStatusCode.NotFound);
            if (!order.IsOpen) return Fail($"This purchase order is already {order.Status.ToLowerInvariant()}.", HttpStatusCode.Conflict);

            foreach (var input in request.Lines)
            {
                var line = order.Lines.Find(x => x.Id == input.LineId);
                if (line is null) return Fail("An item was not found on this purchase order. Reload the page.", HttpStatusCode.BadRequest);
                var left = line.Quantity - line.Received;
                if (input.Quantity > left) return Fail($"Only {left:0.##} {line.Item!.Unit} of {line.Item.Name} are left to receive.", HttpStatusCode.BadRequest);

                var batch = await inventory.GetBatchAsync(line.ItemId, input.BatchNumber, cancellationToken);
                if (batch is null)
                {
                    batch = new StockBatch { ItemId = line.ItemId, BatchNumber = input.BatchNumber, ExpiryDate = input.ExpiryDate };
                    inventory.Add(batch);
                }
                else if (input.ExpiryDate is not null && input.ExpiryDate != batch.ExpiryDate)
                {
                    if (batch.ExpiryDate is not null && batch.Quantity > 0)
                        return Fail($"Batch {batch.BatchNumber} is already in stock with expiry {batch.ExpiryDate:d MMM yyyy}.", HttpStatusCode.Conflict);
                    batch.ExpiryDate = input.ExpiryDate;
                }
                var movement = batch.Move(false, input.Quantity!.Value, request.ReceivedOn!.Value, line.UnitCost, null)!;
                movement.PurchaseOrderId = order.Id;
                inventory.Add(movement);
                line.Received += input.Quantity.Value;
            }
            order.Status = order.Lines.TrueForAll(x => x.Received >= x.Quantity) ? PurchaseStatuses.Received : PurchaseStatuses.PartlyReceived;
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return ApiResponse<PurchaseOrderDto>.Success(PurchaseOrderDto.From(order), "Stock received.");
        }

        private static ApiResponse<PurchaseOrderDto> Fail(string error, HttpStatusCode code) => ApiResponse<PurchaseOrderDto>.Fail(error, code);
    }

    // Jo aa chuka wo stock mein rehta hai; baaki ab nahi aayega
    public record CancelPurchaseOrderCommand(Guid Id) : IRequest<ApiResponse<PurchaseOrderDto>>;

    public class CancelPurchaseOrderCommandHandler(IPurchaseOrderRepository orders, IUnitOfWork unitOfWork)
        : IRequestHandler<CancelPurchaseOrderCommand, ApiResponse<PurchaseOrderDto>>
    {
        public async Task<ApiResponse<PurchaseOrderDto>> Handle(CancelPurchaseOrderCommand request, CancellationToken cancellationToken)
        {
            var order = await orders.GetFullAsync(request.Id, cancellationToken);
            if (order is null) return ApiResponse<PurchaseOrderDto>.Fail("Purchase order not found.", HttpStatusCode.NotFound);
            if (!order.IsOpen)
                return ApiResponse<PurchaseOrderDto>.Fail($"This purchase order is already {order.Status.ToLowerInvariant()}.", HttpStatusCode.Conflict);
            order.Status = PurchaseStatuses.Cancelled;
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return ApiResponse<PurchaseOrderDto>.Success(PurchaseOrderDto.From(order), "Purchase order cancelled.");
        }
    }
}
