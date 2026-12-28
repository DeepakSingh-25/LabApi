using Lab.Domain.Constants;
using Lab.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lab.Persistence.Configurations
{
    public class LabTestConfiguration : IEntityTypeConfiguration<LabTest>
    {
        public void Configure(EntityTypeBuilder<LabTest> builder)
        {
            builder.ToTable("tb_tests");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Code).HasMaxLength(20).IsRequired();
            builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
            builder.Property(x => x.SampleType).HasMaxLength(50).IsRequired();
            builder.Property(x => x.Container).HasMaxLength(100);
            builder.Property(x => x.Price).HasPrecision(10, 2);
            builder.Property(x => x.Preparation).HasMaxLength(500);

            // Code aur naam ek lab ke andar unique
            builder.HasIndex(x => new { x.CompanyId, x.Code })
                .IsUnique()
                .HasDatabaseName(DbIndexes.LabTestCode)
                .HasFilter("[IsDeleted] = 0");
            builder.HasIndex(x => new { x.CompanyId, x.Name })
                .IsUnique()
                .HasDatabaseName(DbIndexes.LabTestName)
                .HasFilter("[IsDeleted] = 0");

            builder.HasOne(x => x.Company)
                .WithMany()
                .HasForeignKey(x => x.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.Category)
                .WithMany()
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
