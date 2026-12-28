using Lab.Domain.Constants;
using Lab.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lab.Persistence.Configurations
{
    public class PackageConfiguration : IEntityTypeConfiguration<Package>
    {
        public void Configure(EntityTypeBuilder<Package> builder)
        {
            builder.ToTable("tb_packages");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Code).HasMaxLength(20).IsRequired();
            builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
            builder.Property(x => x.Price).HasPrecision(10, 2);
            builder.Property(x => x.Description).HasMaxLength(500);

            // Code aur naam ek lab ke andar unique
            builder.HasIndex(x => new { x.CompanyId, x.Code })
                .IsUnique()
                .HasDatabaseName(DbIndexes.PackageCode)
                .HasFilter("[IsDeleted] = 0");
            builder.HasIndex(x => new { x.CompanyId, x.Name })
                .IsUnique()
                .HasDatabaseName(DbIndexes.PackageName)
                .HasFilter("[IsDeleted] = 0");

            builder.HasOne(x => x.Company)
                .WithMany()
                .HasForeignKey(x => x.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            // Sirf jod: kaunsa test kis package mein hai
            builder.HasMany(x => x.Tests)
                .WithMany()
                .UsingEntity(
                    "tb_package_tests",
                    test => test.HasOne(typeof(LabTest)).WithMany().HasForeignKey("TestId").OnDelete(DeleteBehavior.Restrict),
                    package => package.HasOne(typeof(Package)).WithMany().HasForeignKey("PackageId").OnDelete(DeleteBehavior.Cascade),
                    join => join.HasKey("PackageId", "TestId"));
        }
    }
}
