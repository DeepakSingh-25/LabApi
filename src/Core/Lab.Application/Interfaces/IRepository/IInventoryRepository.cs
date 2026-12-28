using Lab.Domain.Entities;

namespace Lab.Application.Interfaces.IRepository
{
    // Company filter ApplicationDbContext khud lagata hai (ICompanyOwned)
    public interface IInventoryRepository : IRepository<InventoryItem>
    {
        // Item ke batches bhi saath
        // onlyLow: chalu items jo khatam hone wale hain. Batches saath mein aate hain
        Task<(List<InventoryItem> Rows, int Total)> SearchItemsAsync(
            string? text, string? category, bool onlyLow, int skip, int take, CancellationToken cancellationToken = default);
        Task<InventoryItem?> GetItemWithBatchesAsync(Guid id, CancellationToken cancellationToken = default);
        Task<bool> ItemCodeExistsAsync(string code, Guid? excludeId, CancellationToken cancellationToken = default);
        Task<bool> ItemIsUsedAsync(Guid itemId, CancellationToken cancellationToken = default);
        // Jisme maal bacha hai; jaldi expire hone wala pehle
        // Jisme maal bacha hai, jaldi expire hone wala pehle
        Task<(List<StockBatch> Rows, int Total)> SearchBatchesAsync(
            string? text, DateOnly? expiresFrom, DateOnly? expiresTo, int skip, int take, CancellationToken cancellationToken = default);
        Task<StockBatch?> GetBatchAsync(Guid itemId, string batchNumber, CancellationToken cancellationToken = default);
        void Add(StockBatch batch);
        void Add(StockMovement movement);
        Task<(List<StockMovement> Rows, int Total)> SearchMovementsAsync(
            string? text, bool? isOut, DateOnly? from, DateOnly? to, int skip, int take, CancellationToken cancellationToken = default);
    }

    public interface ISupplierRepository : IRepository<Supplier>
    {
        Task<(List<Supplier> Rows, int Total)> SearchAsync(string? text, bool? isActive, int skip, int take, CancellationToken cancellationToken = default);
        Task<bool> NameExistsAsync(string name, Guid? excludeId, CancellationToken cancellationToken = default);
    }

    public interface IPurchaseOrderRepository : IRepository<PurchaseOrder>
    {
        Task<(List<PurchaseOrder> Rows, int Total)> SearchAsync(
            string? text, string? status, int skip, int take, CancellationToken cancellationToken = default);
        // Supplier, lines aur items ke saath (tracked)
        Task<PurchaseOrder?> GetFullAsync(Guid id, CancellationToken cancellationToken = default);
        Task<int> NextNumberAsync(CancellationToken cancellationToken = default);
        Task<int> CountForSupplierAsync(Guid supplierId, CancellationToken cancellationToken = default);
    }
}
