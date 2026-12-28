using Lab.Domain.Constants;
using Lab.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lab.Persistence.Configurations
{
    public class TestCategoryConfiguration : IEntityTypeConfiguration<TestCategory>
    {
        public void Configure(EntityTypeBuilder<TestCategory> builder)
        {
            builder.ToTable("tb_test_categories");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Code).HasMaxLength(20).IsRequired();
            builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
            builder.Property(x => x.Description).HasMaxLength(500);

            // Code aur naam ek lab ke andar unique; doosri lab wahi code rakh sakti hai
            builder.HasIndex(x => new { x.CompanyId, x.Code })
                .IsUnique()
                .HasDatabaseName(DbIndexes.TestCategoryCode)
                .HasFilter("[IsDeleted] = 0");
            builder.HasIndex(x => new { x.CompanyId, x.Name })
                .IsUnique()
                .HasDatabaseName(DbIndexes.TestCategoryName)
                .HasFilter("[IsDeleted] = 0");

            builder.HasOne(x => x.Company)
                .WithMany()
                .HasForeignKey(x => x.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
