using Lab.Domain.Constants;
using Lab.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lab.Persistence.Configurations
{
    // Id hamesha code deta hai (Guid.NewGuid). ValueGeneratedNever ke bina EF list mein joda gaya naya child "badla hua" samajhta hai
    public class BookingConfiguration : IEntityTypeConfiguration<Booking>
    {
        public void Configure(EntityTypeBuilder<Booking> builder)
        {
            builder.ToTable("tb_bookings");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Id).ValueGeneratedNever();
            // Do log ek saath badlein to doosre ko 409 milta hai (payment ke beech cancel, waghairah)
            builder.Property(x => x.Status).HasMaxLength(20).IsRequired().IsConcurrencyToken();
            builder.Property(x => x.Notes).HasMaxLength(500);
            builder.Property(x => x.CancelReason).HasMaxLength(300);
            builder.Property(x => x.GrossAmount).HasPrecision(12, 2);
            builder.Property(x => x.DiscountAmount).HasPrecision(12, 2);
            builder.Property(x => x.TaxPercent).HasPrecision(5, 2);
            builder.Property(x => x.TaxAmount).HasPrecision(12, 2);
            builder.Property(x => x.NetAmount).HasPrecision(12, 2);
            builder.Property(x => x.PaidAmount).HasPrecision(12, 2).IsConcurrencyToken();

            // Filter nahi: number kabhi dobara nahi milta
            builder.HasIndex(x => new { x.CompanyId, x.Number }).IsUnique().HasDatabaseName(DbIndexes.BookingNumber);
            builder.HasIndex(x => new { x.CompanyId, x.BookingDate });

            builder.HasOne(x => x.Company).WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.Patient).WithMany().HasForeignKey(x => x.PatientId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.Doctor).WithMany().HasForeignKey(x => x.DoctorId).OnDelete(DeleteBehavior.Restrict);
            builder.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.BookingId).OnDelete(DeleteBehavior.Cascade);
        }
    }

    public class BookingItemConfiguration : IEntityTypeConfiguration<BookingItem>
    {
        public void Configure(EntityTypeBuilder<BookingItem> builder)
        {
            builder.ToTable("tb_booking_items");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Id).ValueGeneratedNever();
            builder.Property(x => x.Code).HasMaxLength(20).IsRequired();
            builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
            builder.Property(x => x.Price).HasPrecision(10, 2);
            builder.HasOne<LabTest>().WithMany().HasForeignKey(x => x.TestId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<Package>().WithMany().HasForeignKey(x => x.PackageId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
    {
        public void Configure(EntityTypeBuilder<Payment> builder)
        {
            builder.ToTable("tb_payments");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Id).ValueGeneratedNever();
            builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
            builder.Property(x => x.Amount).HasPrecision(12, 2);
            builder.Property(x => x.Method).HasMaxLength(20).IsRequired();
            builder.Property(x => x.Reference).HasMaxLength(100);
            builder.Property(x => x.Reason).HasMaxLength(300);
            // Do log ek saath paisa jama karein to doosra rukta hai, warna bill se zyada jama ho jaata
            builder.HasIndex(x => new { x.BookingId, x.Sequence }).IsUnique();
            builder.HasIndex(x => new { x.CompanyId, x.PaidOn });
            builder.HasOne(x => x.Booking).WithMany(x => x.Payments).HasForeignKey(x => x.BookingId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class TestOrderConfiguration : IEntityTypeConfiguration<TestOrder>
    {
        public void Configure(EntityTypeBuilder<TestOrder> builder)
        {
            builder.ToTable("tb_test_orders");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Id).ValueGeneratedNever();
            builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
            builder.Property(x => x.TestCode).HasMaxLength(20).IsRequired();
            builder.Property(x => x.TestName).HasMaxLength(150).IsRequired();
            builder.Property(x => x.SampleType).HasMaxLength(50).IsRequired();
            builder.Property(x => x.Container).HasMaxLength(100);
            builder.Property(x => x.Status).HasMaxLength(20).IsRequired().IsConcurrencyToken();
            builder.Property(x => x.Priority).HasMaxLength(10).IsRequired();
            builder.Property(x => x.Remarks).HasMaxLength(500);
            builder.Property(x => x.EnteredBy).HasMaxLength(256);
            builder.Property(x => x.VerifiedBy).HasMaxLength(256);
            builder.Property(x => x.VerifierRemarks).HasMaxLength(500);
            builder.Property(x => x.ApprovedBy).HasMaxLength(256);
            builder.HasIndex(x => new { x.BookingId, x.Sequence }).IsUnique();
            builder.HasIndex(x => new { x.CompanyId, x.Status });
            builder.HasOne(x => x.Booking).WithMany(x => x.Orders).HasForeignKey(x => x.BookingId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<LabTest>().WithMany().HasForeignKey(x => x.TestId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.Sample).WithMany().HasForeignKey(x => x.SampleId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.Technician).WithMany().HasForeignKey(x => x.TechnicianId).OnDelete(DeleteBehavior.Restrict);
            builder.HasMany(x => x.Results).WithOne().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
            builder.HasMany(x => x.Retests).WithOne(x => x.Order).HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class TestResultConfiguration : IEntityTypeConfiguration<TestResult>
    {
        public void Configure(EntityTypeBuilder<TestResult> builder)
        {
            builder.ToTable("tb_test_results");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Id).ValueGeneratedNever();
            builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
            builder.Property(x => x.Unit).HasMaxLength(30);
            builder.Property(x => x.Value).HasMaxLength(500).IsRequired();
            builder.Property(x => x.Flag).HasMaxLength(20);
            builder.Property(x => x.RangeText).HasMaxLength(60);
            builder.HasIndex(x => new { x.OrderId, x.Attempt, x.Position }).IsUnique();
        }
    }

    public class RetestConfiguration : IEntityTypeConfiguration<Retest>
    {
        public void Configure(EntityTypeBuilder<Retest> builder)
        {
            builder.ToTable("tb_retests");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Id).ValueGeneratedNever();
            builder.Property(x => x.Reason).HasMaxLength(300).IsRequired();
            builder.Property(x => x.RequestedBy).HasMaxLength(256).IsRequired();
            builder.HasIndex(x => new { x.OrderId, x.Attempt }).IsUnique();
        }
    }

    public class SampleConfiguration : IEntityTypeConfiguration<Sample>
    {
        public void Configure(EntityTypeBuilder<Sample> builder)
        {
            builder.ToTable("tb_samples");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Id).ValueGeneratedNever();
            builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
            builder.Property(x => x.SampleType).HasMaxLength(50).IsRequired();
            builder.Property(x => x.Container).HasMaxLength(100);
            builder.Property(x => x.TestNames).HasMaxLength(2000).IsRequired();
            builder.Property(x => x.Status).HasMaxLength(20).IsRequired().IsConcurrencyToken();
            builder.Property(x => x.CollectedBy).HasMaxLength(100).IsRequired();
            builder.Property(x => x.Notes).HasMaxLength(500);
            builder.Property(x => x.ReceivedBy).HasMaxLength(256);
            builder.Property(x => x.RejectedBy).HasMaxLength(256);
            builder.Property(x => x.RejectReason).HasMaxLength(50);
            builder.Property(x => x.RejectRemarks).HasMaxLength(500);
            builder.HasIndex(x => new { x.BookingId, x.Sequence }).IsUnique();
            builder.HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
            builder.HasOne(x => x.Booking).WithMany(x => x.Samples).HasForeignKey(x => x.BookingId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class LabSettingsConfiguration : IEntityTypeConfiguration<LabSettings>
    {
        public void Configure(EntityTypeBuilder<LabSettings> builder)
        {
            builder.ToTable("tb_lab_settings");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Accreditation).HasMaxLength(200);
            builder.Property(x => x.TaxPercent).HasPrecision(5, 2);
            builder.Property(x => x.InvoiceNote).HasMaxLength(500);
            builder.Property(x => x.ReportNote).HasMaxLength(500);
            builder.HasIndex(x => x.CompanyId).IsUnique();
            builder.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class ReportTemplateConfiguration : IEntityTypeConfiguration<ReportTemplate>
    {
        public void Configure(EntityTypeBuilder<ReportTemplate> builder)
        {
            builder.ToTable("tb_report_templates");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
            builder.Property(x => x.PageSize).HasMaxLength(5).IsRequired();
            builder.Property(x => x.HeaderText).HasMaxLength(300);
            builder.Property(x => x.FooterText).HasMaxLength(500);
            builder.Property(x => x.SignatureText).HasMaxLength(200);
            builder.HasIndex(x => new { x.CompanyId, x.Name }).IsUnique()
                .HasDatabaseName(DbIndexes.ReportTemplateName).HasFilter("[IsDeleted] = 0");
            builder.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
    {
        public void Configure(EntityTypeBuilder<AuditLog> builder)
        {
            builder.ToTable("tb_audit_logs");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.UserName).HasMaxLength(256).IsRequired();
            builder.Property(x => x.Role).HasMaxLength(50).IsRequired();
            builder.Property(x => x.Module).HasMaxLength(50).IsRequired();
            builder.Property(x => x.Action).HasMaxLength(20).IsRequired();
            builder.Property(x => x.Record).HasMaxLength(200).IsRequired();
            builder.Property(x => x.Details).HasMaxLength(1000);
            builder.HasIndex(x => new { x.CompanyId, x.Id });
        }
    }
}
