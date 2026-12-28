using Lab.Domain.Constants;
using Lab.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lab.Persistence.Configurations
{
    public class InventoryItemConfiguration : IEntityTypeConfiguration<InventoryItem>
    {
        public void Configure(EntityTypeBuilder<InventoryItem> builder)
        {
            builder.ToTable("tb_inventory_items");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Code).HasMaxLength(20).IsRequired();
            builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
            builder.Property(x => x.Category).HasMaxLength(30).IsRequired();
            builder.Property(x => x.Unit).HasMaxLength(30).IsRequired();
            builder.Property(x => x.MinStock).HasPrecision(12, 2);
            builder.HasIndex(x => new { x.CompanyId, x.Code }).IsUnique().HasDatabaseName(DbIndexes.InventoryCode).HasFilter("[IsDeleted] = 0");
            builder.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            builder.HasMany(x => x.Batches).WithOne(x => x.Item).HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
    {
        public void Configure(EntityTypeBuilder<Supplier> builder)
        {
            builder.ToTable("tb_suppliers");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
            builder.Property(x => x.ContactPerson).HasMaxLength(100).IsRequired();
            builder.Property(x => x.MobileNo).HasMaxLength(10).IsRequired();
            builder.Property(x => x.Email).HasMaxLength(256);
            builder.Property(x => x.Address).HasMaxLength(500);
            builder.HasIndex(x => new { x.CompanyId, x.Name }).IsUnique().HasDatabaseName(DbIndexes.SupplierName).HasFilter("[IsDeleted] = 0");
            builder.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class StockBatchConfiguration : IEntityTypeConfiguration<StockBatch>
    {
        public void Configure(EntityTypeBuilder<StockBatch> builder)
        {
            builder.ToTable("tb_stock_batches");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Id).ValueGeneratedNever();
            builder.Property(x => x.BatchNumber).HasMaxLength(50).IsRequired();
            // Do log ek saath maal nikaalein to doosra rukta hai, warna quantity minus mein chali jaati
            builder.Property(x => x.Quantity).HasPrecision(12, 2).IsConcurrencyToken();
            builder.HasIndex(x => new { x.ItemId, x.BatchNumber }).IsUnique();
        }
    }

    public class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
    {
        public void Configure(EntityTypeBuilder<StockMovement> builder)
        {
            builder.ToTable("tb_stock_movements");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Quantity).HasPrecision(12, 2);
            builder.Property(x => x.UnitCost).HasPrecision(12, 2);
            builder.Property(x => x.Note).HasMaxLength(200);
            builder.HasIndex(x => new { x.CompanyId, x.MovedOn });
            builder.HasOne(x => x.Item).WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.Batch).WithMany().HasForeignKey(x => x.BatchId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.PurchaseOrder).WithMany().HasForeignKey(x => x.PurchaseOrderId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class PurchaseOrderConfiguration : IEntityTypeConfiguration<PurchaseOrder>
    {
        public void Configure(EntityTypeBuilder<PurchaseOrder> builder)
        {
            builder.ToTable("tb_purchase_orders");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Status).HasMaxLength(20).IsRequired().IsConcurrencyToken();
            builder.Property(x => x.Notes).HasMaxLength(500);
            builder.Property(x => x.Total).HasPrecision(14, 2);
            builder.HasIndex(x => new { x.CompanyId, x.Number }).IsUnique().HasDatabaseName(DbIndexes.PurchaseNumber);
            builder.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.Supplier).WithMany().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
            builder.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.PurchaseOrderId).OnDelete(DeleteBehavior.Cascade);
        }
    }

    public class PurchaseLineConfiguration : IEntityTypeConfiguration<PurchaseLine>
    {
        public void Configure(EntityTypeBuilder<PurchaseLine> builder)
        {
            builder.ToTable("tb_purchase_lines");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Id).ValueGeneratedNever();
            builder.Property(x => x.Quantity).HasPrecision(12, 2);
            builder.Property(x => x.UnitCost).HasPrecision(12, 2);
            builder.Property(x => x.Received).HasPrecision(12, 2).IsConcurrencyToken();
            builder.HasOne(x => x.Item).WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
