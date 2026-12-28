using Lab.Domain.Constants;
using Lab.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lab.Persistence.Configurations
{
    public class ReferenceRangeConfiguration : IEntityTypeConfiguration<ReferenceRange>
    {
        public void Configure(EntityTypeBuilder<ReferenceRange> builder)
        {
            builder.ToTable("tb_reference_ranges");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Gender).HasMaxLength(10).IsRequired();
            builder.Property(x => x.AgeUnit).HasMaxLength(10).IsRequired();
            builder.Property(x => x.MinValue).HasPrecision(12, 4);
            builder.Property(x => x.MaxValue).HasPrecision(12, 4);
            builder.Property(x => x.CriticalLow).HasPrecision(12, 4);
            builder.Property(x => x.CriticalHigh).HasPrecision(12, 4);

            // Overlap handler dekhta hai; ye index ek saath do baar save hone se rokta hai
            builder.HasIndex(x => new { x.ParameterId, x.Gender, x.AgeUnit, x.AgeFrom })
                .IsUnique()
                .HasDatabaseName(DbIndexes.ReferenceRangeStart)
                .HasFilter("[IsDeleted] = 0");

            builder.HasOne(x => x.Company)
                .WithMany()
                .HasForeignKey(x => x.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.HasOne(x => x.Parameter)
                .WithMany()
                .HasForeignKey(x => x.ParameterId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
