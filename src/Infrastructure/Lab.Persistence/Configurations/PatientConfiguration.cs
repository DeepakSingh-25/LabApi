using Lab.Domain.Constants;
using Lab.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lab.Persistence.Configurations
{
    public class PatientConfiguration : IEntityTypeConfiguration<Patient>
    {
        public void Configure(EntityTypeBuilder<Patient> builder)
        {
            builder.ToTable("tb_patients");
            builder.HasKey(x => x.Id);
            builder.Ignore(x => x.Code);
            builder.Property(x => x.FirstName).HasMaxLength(50).IsRequired();
            builder.Property(x => x.LastName).HasMaxLength(50);
            builder.Property(x => x.Gender).HasMaxLength(10).IsRequired();
            builder.Property(x => x.BloodGroup).HasMaxLength(3);
            builder.Property(x => x.MobileNo).HasMaxLength(15).IsRequired();
            builder.Property(x => x.Email).HasMaxLength(256);
            builder.Property(x => x.EmergencyContact).HasMaxLength(100);
            builder.Property(x => x.Address).HasMaxLength(500);
            builder.Property(x => x.MedicalHistory).HasMaxLength(1000);
            builder.Property(x => x.Allergies).HasMaxLength(500);

            // Filter nahi: delete hue patient ka number bhi kisi aur ko nahi milna chahiye
            builder.HasIndex(x => new { x.CompanyId, x.Number })
                .IsUnique()
                .HasDatabaseName(DbIndexes.PatientNumber);

            // Akela mobile unique nahi: poora parivaar ek number deta hai
            builder.HasIndex(x => new { x.CompanyId, x.MobileNo, x.FirstName, x.LastName })
                .IsUnique()
                .HasDatabaseName(DbIndexes.PatientMobileName)
                .HasFilter("[IsDeleted] = 0");

            builder.HasOne(x => x.Company)
                .WithMany()
                .HasForeignKey(x => x.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
