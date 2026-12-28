using Lab.Application.Interfaces.IRepository;
using Lab.Domain.Entities;
using Lab.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace Lab.Persistence.Repository
{
    public class InventoryRepository(ApplicationDbContext context) : Repository<InventoryItem>(context), IInventoryRepository
    {
        public Task<(List<InventoryItem> Rows, int Total)> SearchItemsAsync(
            string? text, string? category, bool onlyLow, int skip, int take, CancellationToken cancellationToken = default)
        {
            var query = Set.AsNoTracking();
            if (ListQueries.Term(text) is { } term) query = query.Where(x => x.Name.Contains(term) || x.Code.Contains(term));
            if (category is not null) query = query.Where(x => x.Category == category);
            if (onlyLow) query = query.Where(x => x.IsActive && x.Batches.Sum(b => b.Quantity) <= x.MinStock);
            return query.OrderBy(x => x.Name).ThenBy(x => x.Id).Include(x => x.Batches).PageAsync(skip, take, cancellationToken);
        }

        public Task<InventoryItem?> GetItemWithBatchesAsync(Guid id, CancellationToken cancellationToken = default) =>
            Set.AsNoTracking().Include(x => x.Batches).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        public Task<bool> ItemCodeExistsAsync(string code, Guid? excludeId, CancellationToken cancellationToken = default) =>
            Set.AnyAsync(x => x.Code == code && x.Id != excludeId, cancellationToken);

        public async Task<bool> ItemIsUsedAsync(Guid itemId, CancellationToken cancellationToken = default) =>
            await Context.StockMovements.AnyAsync(x => x.ItemId == itemId, cancellationToken) ||
            await Context.PurchaseOrders.AnyAsync(x => x.Lines.Any(l => l.ItemId == itemId), cancellationToken);

        public Task<(List<StockBatch> Rows, int Total)> SearchBatchesAsync(
            string? text, DateOnly? expiresFrom, DateOnly? expiresTo, int skip, int take, CancellationToken cancellationToken = default)
        {
            var query = Context.StockBatches.AsNoTracking().Where(x => x.Quantity > 0);
            if (ListQueries.Term(text) is { } term)
                query = query.Where(x => x.Item!.Name.Contains(term) || x.Item.Code.Contains(term) || x.BatchNumber.Contains(term));
            if (expiresFrom is not null) query = query.Where(x => x.ExpiryDate >= expiresFrom);
            if (expiresTo is not null) query = query.Where(x => x.ExpiryDate <= expiresTo);
            return query.OrderBy(x => x.ExpiryDate == null).ThenBy(x => x.ExpiryDate).ThenBy(x => x.Item!.Name).ThenBy(x => x.Id)
                .Include(x => x.Item).PageAsync(skip, take, cancellationToken);
        }

        public Task<StockBatch?> GetBatchAsync(Guid itemId, string batchNumber, CancellationToken cancellationToken = default) =>
            Context.StockBatches.FirstOrDefaultAsync(x => x.ItemId == itemId && x.BatchNumber == batchNumber, cancellationToken);

        public void Add(StockBatch batch) => Context.Add(batch);
        public void Add(StockMovement movement) => Context.Add(movement);

        public async Task<(List<StockMovement> Rows, int Total)> SearchMovementsAsync(
            string? text, bool? isOut, DateOnly? from, DateOnly? to, int skip, int take, CancellationToken cancellationToken = default)
        {
            var query = Context.StockMovements.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(text))
            {
                text = text.Trim();
                query = query.Where(x => x.Item!.Name.Contains(text) || x.Item.Code.Contains(text) || x.Batch!.BatchNumber.Contains(text));
            }
            if (isOut is not null) query = query.Where(x => x.IsOut == isOut);
            if (from is not null) query = query.Where(x => x.MovedOn >= from);
            if (to is not null) query = query.Where(x => x.MovedOn <= to);

            var total = await query.CountAsync(cancellationToken);
            var rows = await query.OrderByDescending(x => x.MovedOn).ThenByDescending(x => x.CreatedOn).Skip(skip).Take(take)
                .Include(x => x.Item).Include(x => x.Batch).Include(x => x.PurchaseOrder).ToListAsync(cancellationToken);
            return (rows, total);
        }
    }

    public class SupplierRepository(ApplicationDbContext context) : Repository<Supplier>(context), ISupplierRepository
    {
        public Task<(List<Supplier> Rows, int Total)> SearchAsync(string? text, bool? isActive, int skip, int take, CancellationToken cancellationToken = default)
        {
            var query = Set.AsNoTracking();
            if (ListQueries.Term(text) is { } term)
            {
                var phone = ListQueries.Phone(term);
                query = query.Where(x => x.Name.Contains(term) || x.ContactPerson.Contains(term) || x.MobileNo.Contains(phone));
            }
            if (isActive is { } active) query = query.Where(x => x.IsActive == active);
            return query.OrderBy(x => x.Name).ThenBy(x => x.Id).PageAsync(skip, take, cancellationToken);
        }

        public Task<bool> NameExistsAsync(string name, Guid? excludeId, CancellationToken cancellationToken = default) =>
            Set.AnyAsync(x => x.Name == name && x.Id != excludeId, cancellationToken);
    }

    public class PurchaseOrderRepository(ApplicationDbContext context) : Repository<PurchaseOrder>(context), IPurchaseOrderRepository
    {
        private const int FirstNumber = 1001;

        public async Task<(List<PurchaseOrder> Rows, int Total)> SearchAsync(
            string? text, string? status, int skip, int take, CancellationToken cancellationToken = default)
        {
            var query = Set.AsNoTracking();
            text = text?.Trim();
            if (!string.IsNullOrEmpty(text))
            {
                var digits = text.StartsWith("PO", StringComparison.OrdinalIgnoreCase) ? text[2..].TrimStart(' ', '-') : text;
                int? number = int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : null;
                query = query.Where(x => x.Number == number || x.Supplier!.Name.Contains(text) || x.Lines.Any(l => l.Item!.Name.Contains(text)));
            }
            if (status is not null) query = query.Where(x => x.Status == status);

            var total = await query.CountAsync(cancellationToken);
            var rows = await Full(query.OrderByDescending(x => x.Number).Skip(skip).Take(take)).ToListAsync(cancellationToken);
            return (rows, total);
        }

        public Task<PurchaseOrder?> GetFullAsync(Guid id, CancellationToken cancellationToken = default) =>
            Full(Set).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        public async Task<int> NextNumberAsync(CancellationToken cancellationToken = default) =>
            (await Set.IgnoreQueryFilters([ApplicationDbContext.SoftDeleteFilter]).MaxAsync(x => (int?)x.Number, cancellationToken)
                ?? FirstNumber - 1) + 1;

        public Task<int> CountForSupplierAsync(Guid supplierId, CancellationToken cancellationToken = default) =>
            Set.CountAsync(x => x.SupplierId == supplierId, cancellationToken);

        private static IQueryable<PurchaseOrder> Full(IQueryable<PurchaseOrder> query) =>
            query.Include(x => x.Supplier).Include(x => x.Lines).ThenInclude(x => x.Item);
    }
}
