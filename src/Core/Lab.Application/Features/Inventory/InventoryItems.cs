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
    public record InventoryItemDto(Guid Id, string Code, string Name, string Category, string Unit, decimal Quantity, decimal MinStock, bool IsActive)
    {
        // Batches saath mein load hone chahiye
        public static InventoryItemDto From(InventoryItem x) => new(
            x.Id, x.Code, x.Name, x.Category, x.Unit, x.Batches.Sum(b => b.Quantity), x.MinStock, x.IsActive);
    }

    public record SupplierDto(Guid Id, string Name, string ContactPerson, string MobileNo, string? Email, string? Address, bool IsActive)
    {
        public static SupplierDto From(Supplier x) => new(x.Id, x.Name, x.ContactPerson, x.MobileNo, x.Email, x.Address, x.IsActive);
    }

    public static class InventoryRules
    {
        public const decimal Max = 1_000_000;
        public static bool IsQuantity(decimal? value) => value is >= 0 and <= Max && decimal.Round(value.Value, 2) == value;
        public static string? TrimOrNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    // ---- Items ----
    public record SearchInventoryItemsQuery(string? Text, string? Category = null, bool OnlyLow = false, int Skip = 0, int Take = 30)
        : IRequest<ApiResponse<DataGridResult<InventoryItemDto>>>, IPagedQuery;

    public class SearchInventoryItemsQueryValidator : PagedQueryValidator<SearchInventoryItemsQuery>;

    public class SearchInventoryItemsQueryHandler(IInventoryRepository inventory)
        : IRequestHandler<SearchInventoryItemsQuery, ApiResponse<DataGridResult<InventoryItemDto>>>
    {
        public async Task<ApiResponse<DataGridResult<InventoryItemDto>>> Handle(SearchInventoryItemsQuery request, CancellationToken cancellationToken)
        {
            var (rows, total) = await inventory.SearchItemsAsync(
                request.Text, request.Category, request.OnlyLow, request.Skip, request.Take, cancellationToken);
            return ApiResponse<DataGridResult<InventoryItemDto>>.Success(new([.. rows.Select(InventoryItemDto.From)], total));
        }
    }

    // OpeningQuantity sirf naye item par; baad mein stock Stock Management se
    public record SaveInventoryItemCommand(
        string Code, string Name, string Category, string Unit, decimal? MinStock, decimal OpeningQuantity = 0, bool IsActive = true)
        : IRequest<ApiResponse<InventoryItemDto>>
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public Guid? Id { get; init; }
        public string Code { get; init; } = (Code ?? "").Trim().ToUpperInvariant();
        public string Name { get; init; } = (Name ?? "").Trim();
        public string Unit { get; init; } = (Unit ?? "").Trim();
    }

    public class SaveInventoryItemCommandValidator : AbstractValidator<SaveInventoryItemCommand>
    {
        public SaveInventoryItemCommandValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(x => x.Code).NotEmpty().WithMessage("Item Code is required").MaximumLength(20).WithMessage("Item Code must be 20 characters or fewer");
            RuleFor(x => x.Name).NotEmpty().WithMessage("Item Name is required").MaximumLength(150).WithMessage("Item Name must be 150 characters or fewer");
            RuleFor(x => x.Category).Must(c => InventoryCategories.All.Contains(c)).WithMessage("Select a valid Category");
            RuleFor(x => x.Unit).NotEmpty().WithMessage("Unit is required").MaximumLength(30).WithMessage("Unit must be 30 characters or fewer");
            RuleFor(x => x.MinStock).NotNull().WithMessage("Minimum Stock is required")
                .Must(InventoryRules.IsQuantity).WithMessage("Minimum Stock must be 0 or more, with at most 2 decimal places");
            RuleFor(x => x.OpeningQuantity).Must(q => InventoryRules.IsQuantity(q)).WithMessage("Opening Quantity must be 0 or more, with at most 2 decimal places");
        }
    }

    public class SaveInventoryItemCommandHandler(
        ICurrentUserService currentUser, IInventoryRepository inventory, IUnitOfWork unitOfWork, TimeProvider clock)
        : IRequestHandler<SaveInventoryItemCommand, ApiResponse<InventoryItemDto>>
    {
        private const string CodeTaken = "An item with this code already exists.";

        public async Task<ApiResponse<InventoryItemDto>> Handle(SaveInventoryItemCommand request, CancellationToken cancellationToken)
        {
            if (currentUser.CompanyId is null) return Fail("Company not linked. Please contact support.", HttpStatusCode.Conflict);
            var isNew = request.Id is null;
            var item = isNew ? new InventoryItem() : await inventory.GetByIdAsync(request.Id!.Value, cancellationToken);
            if (item is null) return Fail("Item not found.", HttpStatusCode.NotFound);
            if (await inventory.ItemCodeExistsAsync(request.Code, request.Id, cancellationToken)) return Fail(CodeTaken, HttpStatusCode.Conflict);

            item.Code = request.Code;
            item.Name = request.Name;
            item.Category = request.Category;
            item.Unit = request.Unit;
            item.MinStock = request.MinStock!.Value;
            item.IsActive = request.IsActive;
            if (isNew)
            {
                await inventory.AddAsync(item, cancellationToken);
                if (request.OpeningQuantity > 0)
                {
                    var batch = new StockBatch { ItemId = item.Id, BatchNumber = "OPENING" };
                    inventory.Add(batch);
                    inventory.Add(batch.Move(false, request.OpeningQuantity, clock.Today(), null, "Opening stock")!);
                }
            }
            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (DuplicateKeyException ex) when (ex.IndexName is DbIndexes.InventoryCode)
            {
                return Fail(CodeTaken, HttpStatusCode.Conflict);
            }
            // Edit par batches load nahi the
            var saved = (await inventory.GetItemWithBatchesAsync(item.Id, cancellationToken))!;
            return ApiResponse<InventoryItemDto>.Success(
                InventoryItemDto.From(saved), isNew ? "Item added." : "Item updated.", isNew ? HttpStatusCode.Created : HttpStatusCode.OK);
        }

        private static ApiResponse<InventoryItemDto> Fail(string error, HttpStatusCode code) => ApiResponse<InventoryItemDto>.Fail(error, code);
    }

    public record DeleteInventoryItemCommand(Guid Id) : IRequest<ApiResponse<bool>>;

    public class DeleteInventoryItemCommandHandler(IInventoryRepository inventory, IUnitOfWork unitOfWork)
        : IRequestHandler<DeleteInventoryItemCommand, ApiResponse<bool>>
    {
        public async Task<ApiResponse<bool>> Handle(DeleteInventoryItemCommand request, CancellationToken cancellationToken)
        {
            var item = await inventory.GetByIdAsync(request.Id, cancellationToken);
            if (item is null) return ApiResponse<bool>.Fail("Item not found.", HttpStatusCode.NotFound);
            if (await inventory.ItemIsUsedAsync(item.Id, cancellationToken))
                return ApiResponse<bool>.Fail("This item has stock entries or purchase orders. Set it to Inactive instead.", HttpStatusCode.Conflict);
            inventory.SoftDelete(item);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return ApiResponse<bool>.Success(true, "Item deleted.");
        }
    }

    // ---- Suppliers ----
    public record SearchSuppliersQuery(string? Text, bool? IsActive = null, int Skip = 0, int Take = 30)
        : IRequest<ApiResponse<DataGridResult<SupplierDto>>>, IPagedQuery;

    public class SearchSuppliersQueryValidator : PagedQueryValidator<SearchSuppliersQuery>;

    public class SearchSuppliersQueryHandler(ISupplierRepository suppliers)
        : IRequestHandler<SearchSuppliersQuery, ApiResponse<DataGridResult<SupplierDto>>>
    {
        public async Task<ApiResponse<DataGridResult<SupplierDto>>> Handle(SearchSuppliersQuery request, CancellationToken cancellationToken)
        {
            var (rows, total) = await suppliers.SearchAsync(request.Text, request.IsActive, request.Skip, request.Take, cancellationToken);
            return ApiResponse<DataGridResult<SupplierDto>>.Success(new([.. rows.Select(SupplierDto.From)], total));
        }
    }

    public record SaveSupplierCommand(
        string Name, string ContactPerson, string MobileNo, string? Email, string? Address, bool IsActive = true) : IRequest<ApiResponse<SupplierDto>>
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public Guid? Id { get; init; }
        public string Name { get; init; } = (Name ?? "").Trim();
        public string ContactPerson { get; init; } = (ContactPerson ?? "").Trim();
        public string MobileNo { get; init; } = (MobileNo ?? "").Trim();
        public string? Email { get; init; } = InventoryRules.TrimOrNull(Email)?.ToLowerInvariant();
        public string? Address { get; init; } = InventoryRules.TrimOrNull(Address);
    }

    public class SaveSupplierCommandValidator : AbstractValidator<SaveSupplierCommand>
    {
        public SaveSupplierCommandValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(x => x.Name).NotEmpty().WithMessage("Supplier Name is required").MaximumLength(150).WithMessage("Supplier Name must be 150 characters or fewer");
            RuleFor(x => x.ContactPerson).NotEmpty().WithMessage("Contact Person is required")
                .MaximumLength(100).WithMessage("Contact Person must be 100 characters or fewer");
            RuleFor(x => x.MobileNo).Must(ContactRules.IsMobile).WithMessage("Enter a valid 10 digit mobile number");
            RuleFor(x => x.Email).Must(e => e is null || (e.Length <= 256 && ContactRules.IsEmail(e))).WithMessage("Enter a valid Email");
            RuleFor(x => x.Address).MaximumLength(500).WithMessage("Address must be 500 characters or fewer");
        }
    }

    public class SaveSupplierCommandHandler(ICurrentUserService currentUser, ISupplierRepository suppliers, IUnitOfWork unitOfWork)
        : IRequestHandler<SaveSupplierCommand, ApiResponse<SupplierDto>>
    {
        private const string NameTaken = "A supplier with this name already exists.";

        public async Task<ApiResponse<SupplierDto>> Handle(SaveSupplierCommand request, CancellationToken cancellationToken)
        {
            if (currentUser.CompanyId is null)
                return ApiResponse<SupplierDto>.Fail("Company not linked. Please contact support.", HttpStatusCode.Conflict);
            var isNew = request.Id is null;
            var supplier = isNew ? new Supplier() : await suppliers.GetByIdAsync(request.Id!.Value, cancellationToken);
            if (supplier is null) return ApiResponse<SupplierDto>.Fail("Supplier not found.", HttpStatusCode.NotFound);
            if (await suppliers.NameExistsAsync(request.Name, request.Id, cancellationToken))
                return ApiResponse<SupplierDto>.Fail(NameTaken, HttpStatusCode.Conflict);

            supplier.Name = request.Name;
            supplier.ContactPerson = request.ContactPerson;
            supplier.MobileNo = request.MobileNo;
            supplier.Email = request.Email;
            supplier.Address = request.Address;
            supplier.IsActive = request.IsActive;
            if (isNew) await suppliers.AddAsync(supplier, cancellationToken);
            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (DuplicateKeyException ex) when (ex.IndexName is DbIndexes.SupplierName)
            {
                return ApiResponse<SupplierDto>.Fail(NameTaken, HttpStatusCode.Conflict);
            }
            return ApiResponse<SupplierDto>.Success(
                SupplierDto.From(supplier), isNew ? "Supplier added." : "Supplier updated.", isNew ? HttpStatusCode.Created : HttpStatusCode.OK);
        }
    }

    public record DeleteSupplierCommand(Guid Id) : IRequest<ApiResponse<bool>>;

    public class DeleteSupplierCommandHandler(ISupplierRepository suppliers, IPurchaseOrderRepository orders, IUnitOfWork unitOfWork)
        : IRequestHandler<DeleteSupplierCommand, ApiResponse<bool>>
    {
        public async Task<ApiResponse<bool>> Handle(DeleteSupplierCommand request, CancellationToken cancellationToken)
        {
            var supplier = await suppliers.GetByIdAsync(request.Id, cancellationToken);
            if (supplier is null) return ApiResponse<bool>.Fail("Supplier not found.", HttpStatusCode.NotFound);
            if (await orders.CountForSupplierAsync(supplier.Id, cancellationToken) > 0)
                return ApiResponse<bool>.Fail("This supplier has purchase orders. Set it to Inactive instead.", HttpStatusCode.Conflict);
            suppliers.SoftDelete(supplier);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return ApiResponse<bool>.Success(true, "Supplier deleted.");
        }
    }
}
