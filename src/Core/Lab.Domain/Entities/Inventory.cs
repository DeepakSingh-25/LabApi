using Lab.Domain.Common;
using Lab.Domain.Constants;

namespace Lab.Domain.Entities
{
    // Reagent, tube, kit... Kitna bacha hai ye batches ka jod hai, yahan nahi likha
    public class InventoryItem : BaseEntity, ICompanyOwned
    {
        public Guid CompanyId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        // Itna ya isse kam bache to "Low stock"
        public decimal MinStock { get; set; }
        public bool IsActive { get; set; } = true;
        public List<StockBatch> Batches { get; set; } = [];
    }

    public class Supplier : BaseEntity, ICompanyOwned
    {
        public Guid CompanyId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string ContactPerson { get; set; } = string.Empty;
        public string MobileNo { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? Address { get; set; }
        public bool IsActive { get; set; } = true;
    }

    // Ek item ka ek batch: expiry isi ki hoti hai
    public class StockBatch : BaseEntity, ICompanyOwned
    {
        public Guid CompanyId { get; set; }
        public Guid ItemId { get; set; }
        public InventoryItem? Item { get; set; }
        public string BatchNumber { get; set; } = string.Empty;
        public DateOnly? ExpiryDate { get; set; }
        public decimal Quantity { get; set; }

        // Null = maal kam hai
        public StockMovement? Move(bool isOut, decimal quantity, DateOnly date, decimal? unitCost, string? note)
        {
            if (isOut && quantity > Quantity) return null;
            Quantity += isOut ? -quantity : quantity;
            return new StockMovement
            {
                ItemId = ItemId, BatchId = Id, IsOut = isOut, Quantity = quantity, MovedOn = date, UnitCost = unitCost, Note = note
            };
        }
    }

    // Badalta ya delete nahi hota; galti ho to ulti entry
    public class StockMovement : BaseEntity, ICompanyOwned
    {
        public Guid CompanyId { get; set; }
        public Guid ItemId { get; set; }
        public InventoryItem? Item { get; set; }
        public Guid BatchId { get; set; }
        public StockBatch? Batch { get; set; }
        public Guid? PurchaseOrderId { get; set; }
        public PurchaseOrder? PurchaseOrder { get; set; }
        public bool IsOut { get; set; }
        public decimal Quantity { get; set; }
        public decimal? UnitCost { get; set; }
        public DateOnly MovedOn { get; set; }
        public string? Note { get; set; }
    }

    public class PurchaseOrder : BaseEntity, ICompanyOwned
    {
        public Guid CompanyId { get; set; }
        public int Number { get; set; }
        public Guid SupplierId { get; set; }
        public Supplier? Supplier { get; set; }
        public DateOnly OrderDate { get; set; }
        public DateOnly? ExpectedDate { get; set; }
        public string Status { get; set; } = PurchaseStatuses.Ordered;
        public string? Notes { get; set; }
        public decimal Total { get; set; }
        public List<PurchaseLine> Lines { get; set; } = [];

        public string Code => $"PO-{Number}";
        public bool IsOpen => Status is PurchaseStatuses.Ordered or PurchaseStatuses.PartlyReceived;
    }

    public class PurchaseLine
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid PurchaseOrderId { get; set; }
        public Guid ItemId { get; set; }
        public InventoryItem? Item { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitCost { get; set; }
        public decimal Received { get; set; }
    }
}
