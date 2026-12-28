using Lab.Domain.Constants;
using Lab.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lab.Persistence.Configurations
{
    public class TestParameterConfiguration : IEntityTypeConfiguration<TestParameter>
    {
        public void Configure(EntityTypeBuilder<TestParameter> builder)
        {
            builder.ToTable("tb_test_parameters");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
            builder.Property(x => x.Unit).HasMaxLength(30);
            builder.Property(x => x.CriticalLow).HasPrecision(12, 4);
            builder.Property(x => x.CriticalHigh).HasPrecision(12, 4);

            // Naam ek test ke andar unique; Hemoglobin do alag tests mein ho sakta hai
            builder.HasIndex(x => new { x.TestId, x.Name })
                .IsUnique()
                .HasDatabaseName(DbIndexes.TestParameterName)
                .HasFilter("[IsDeleted] = 0");

            builder.HasOne(x => x.Company)
                .WithMany()
                .HasForeignKey(x => x.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.Test)
                .WithMany()
                .HasForeignKey(x => x.TestId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
