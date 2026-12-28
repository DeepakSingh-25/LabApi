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
    public record StockBatchDto(
        Guid Id, Guid ItemId, string ItemCode, string ItemName, string Unit, string BatchNumber, DateOnly? ExpiryDate, decimal Quantity);

    public record StockMovementDto(
        Guid Id, string ItemCode, string ItemName, string Unit, string BatchNumber, DateOnly? ExpiryDate, bool IsOut, decimal Quantity,
        decimal? UnitCost, DateOnly MovedOn, string? Note, string? PurchaseCode, string UpdatedBy)
    {
        // Item, Batch, PurchaseOrder saath mein load hone chahiye
        public static StockMovementDto From(StockMovement x) => new(
            x.Id, x.Item!.Code, x.Item.Name, x.Item.Unit, x.Batch!.BatchNumber, x.Batch.ExpiryDate, x.IsOut, x.Quantity,
            x.UnitCost, x.MovedOn, x.Note, x.PurchaseOrder?.Code, x.CreatedBy ?? "");
    }

    // Expiry page: jisme maal bacha hai. Tareekh dene par bina expiry wale batch nahi aate
    public record SearchStockBatchesQuery(string? Text, DateOnly? ExpiresFrom = null, DateOnly? ExpiresTo = null, int Skip = 0, int Take = 30)
        : IRequest<ApiResponse<DataGridResult<StockBatchDto>>>, IPagedQuery;

    public class SearchStockBatchesQueryValidator : PagedQueryValidator<SearchStockBatchesQuery>;

    public class SearchStockBatchesQueryHandler(IInventoryRepository inventory)
        : IRequestHandler<SearchStockBatchesQuery, ApiResponse<DataGridResult<StockBatchDto>>>
    {
        public async Task<ApiResponse<DataGridResult<StockBatchDto>>> Handle(SearchStockBatchesQuery request, CancellationToken cancellationToken)
        {
            var (rows, total) = await inventory.SearchBatchesAsync(
                request.Text, request.ExpiresFrom, request.ExpiresTo, request.Skip, request.Take, cancellationToken);
            return ApiResponse<DataGridResult<StockBatchDto>>.Success(new([.. rows.Select(x =>
                new StockBatchDto(x.Id, x.ItemId, x.Item!.Code, x.Item.Name, x.Item.Unit, x.BatchNumber, x.ExpiryDate, x.Quantity))], total));
        }
    }

    public record SearchMovementsQuery(string? Text, bool? IsOut, DateOnly? From = null, DateOnly? To = null, int Skip = 0, int Take = 30)
        : IRequest<ApiResponse<DataGridResult<StockMovementDto>>>, IPagedQuery;

    public class SearchMovementsQueryValidator : PagedQueryValidator<SearchMovementsQuery>;

    public class SearchMovementsQueryHandler(IInventoryRepository inventory)
        : IRequestHandler<SearchMovementsQuery, ApiResponse<DataGridResult<StockMovementDto>>>
    {
        public async Task<ApiResponse<DataGridResult<StockMovementDto>>> Handle(SearchMovementsQuery request, CancellationToken cancellationToken)
        {
            var (rows, total) = await inventory.SearchMovementsAsync(
                request.Text, request.IsOut, request.From, request.To, request.Skip, request.Take, cancellationToken);
            return ApiResponse<DataGridResult<StockMovementDto>>.Success(new([.. rows.Select(StockMovementDto.From)], total));
        }
    }

    public record AddMovementCommand(
        Guid? ItemId, bool IsOut, decimal? Quantity, string BatchNumber, DateOnly? ExpiryDate, DateOnly? MovedOn, decimal? UnitCost, string? Note)
        : IRequest<ApiResponse<StockMovementDto>>
    {
        public string BatchNumber { get; init; } = (BatchNumber ?? "").Trim().ToUpperInvariant();
        public string? Note { get; init; } = InventoryRules.TrimOrNull(Note);
    }

    public class AddMovementCommandValidator : AbstractValidator<AddMovementCommand>
    {
        public AddMovementCommandValidator(TimeProvider clock)
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(x => x.ItemId).NotEmpty().WithMessage("Select an item");
            RuleFor(x => x.Quantity).NotNull().WithMessage("Quantity is required")
                .Must(q => q > 0 && InventoryRules.IsQuantity(q)).WithMessage("Quantity must be more than 0, with at most 2 decimal places");
            RuleFor(x => x.BatchNumber).NotEmpty().WithMessage("Batch Number is required").MaximumLength(50).WithMessage("Batch Number must be 50 characters or fewer");
            RuleFor(x => x.MovedOn).NotNull().WithMessage("Date is required").Must(d => d <= clock.Today()).WithMessage("The date can't be in the future");
            RuleFor(x => x.UnitCost).Must(c => c is null || InventoryRules.IsQuantity(c)).WithMessage("Unit Cost must be 0 or more, with at most 2 decimal places");
            RuleFor(x => x.Note).Must(n => StockOutReasons.All.Contains(n)).When(x => x.IsOut).WithMessage("Select a valid Reason");
            RuleFor(x => x.Note).MaximumLength(200).WithMessage("Note must be 200 characters or fewer");
        }
    }

    public class AddMovementCommandHandler(ICurrentUserService currentUser, IInventoryRepository inventory, IUnitOfWork unitOfWork)
        : IRequestHandler<AddMovementCommand, ApiResponse<StockMovementDto>>
    {
        public async Task<ApiResponse<StockMovementDto>> Handle(AddMovementCommand request, CancellationToken cancellationToken)
        {
            if (currentUser.CompanyId is null) return Fail("Company not linked. Please contact support.", HttpStatusCode.Conflict);
            var item = await inventory.GetByIdAsync(request.ItemId!.Value, cancellationToken);
            // Band item ka bacha maal nikaal sakte hain, naya nahi aata
            if (item is null || (!item.IsActive && !request.IsOut)) return Fail("This item is not available. Select another one.", HttpStatusCode.BadRequest);

            var batch = await inventory.GetBatchAsync(item.Id, request.BatchNumber, cancellationToken);
            if (batch is null)
            {
                if (request.IsOut) return Fail("This batch was not found for the item.", HttpStatusCode.BadRequest);
                batch = new StockBatch { ItemId = item.Id, BatchNumber = request.BatchNumber, ExpiryDate = request.ExpiryDate };
                inventory.Add(batch);
            }
            else if (!request.IsOut && request.ExpiryDate is not null && request.ExpiryDate != batch.ExpiryDate)
            {
                // Bhari hui batch ki expiry chupchaap nahi badalni chahiye
                if (batch.ExpiryDate is not null && batch.Quantity > 0)
                    return Fail($"This batch is already in stock with expiry {batch.ExpiryDate:d MMM yyyy}.", HttpStatusCode.Conflict);
                batch.ExpiryDate = request.ExpiryDate;
            }

            var movement = batch.Move(request.IsOut, request.Quantity!.Value, request.MovedOn!.Value, request.IsOut ? null : request.UnitCost, request.Note);
            if (movement is null) return Fail($"Only {batch.Quantity:0.##} {item.Unit} left in this batch.", HttpStatusCode.BadRequest);
            inventory.Add(movement);
            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (DuplicateKeyException)
            {
                return Fail("Someone else just added this batch. Try again.", HttpStatusCode.Conflict);
            }
            movement.Item = item;
            movement.Batch = batch;
            return ApiResponse<StockMovementDto>.Success(
                StockMovementDto.From(movement), request.IsOut ? "Stock taken out." : "Stock added.", HttpStatusCode.Created);
        }

        private static ApiResponse<StockMovementDto> Fail(string error, HttpStatusCode code) => ApiResponse<StockMovementDto>.Fail(error, code);
    }
}
