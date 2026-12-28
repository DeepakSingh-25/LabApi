using Lab.Domain.Constants;
using Lab.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lab.Persistence.Configurations
{
    public class DoctorConfiguration : IEntityTypeConfiguration<Doctor>
    {
        public void Configure(EntityTypeBuilder<Doctor> builder)
        {
            builder.ToTable("tb_doctors");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
            builder.Property(x => x.Specialization).HasMaxLength(100).IsRequired();
            builder.Property(x => x.Hospital).HasMaxLength(150);
            builder.Property(x => x.MobileNo).HasMaxLength(15).IsRequired();
            builder.Property(x => x.Email).HasMaxLength(256);
            builder.Property(x => x.Address).HasMaxLength(500);

            // Akela mobile unique nahi: ek clinic ke do doctor ek hi number de sakte hain
            builder.HasIndex(x => new { x.CompanyId, x.MobileNo, x.Name })
                .IsUnique()
                .HasDatabaseName(DbIndexes.DoctorMobileName)
                .HasFilter("[IsDeleted] = 0");

            builder.HasOne(x => x.Company)
                .WithMany()
                .HasForeignKey(x => x.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
