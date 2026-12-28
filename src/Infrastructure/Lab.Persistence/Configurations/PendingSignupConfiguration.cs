using Lab.Domain.Constants;
using Lab.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Lab.Persistence.Configurations
{
    public class PendingSignupConfiguration : IEntityTypeConfiguration<PendingSignup>
    {
        public void Configure(EntityTypeBuilder<PendingSignup> builder)
        {
            builder.ToTable("tb_pending_signups");
            builder.HasKey(x => x.Id);

            // Lambai tb_companies / tb_users jaisi
            builder.Property(x => x.CompanyName).HasMaxLength(100).IsRequired();
            builder.Property(x => x.Labin).HasMaxLength(15).IsRequired();
            builder.Property(x => x.RegistrationType).HasMaxLength(20).IsRequired();
            builder.Property(x => x.State).HasMaxLength(50).IsRequired();
            builder.Property(x => x.FirstName).HasMaxLength(50).IsRequired();
            builder.Property(x => x.LastName).HasMaxLength(50).IsRequired();
            builder.Property(x => x.Email).HasMaxLength(256).IsRequired();
            builder.Property(x => x.MobileNo).HasMaxLength(10).IsRequired();
            builder.Property(x => x.PasswordHash).HasMaxLength(200).IsRequired();
            builder.Property(x => x.CodeHash).HasMaxLength(64).IsUnicode(false).IsRequired();

            // Resend limit check ke liye
            builder.HasIndex(x => new { x.Email, x.CreatedOn });
            // Mobile se login karke adhoora signup poora karna
            builder.HasIndex(x => x.MobileNo);

            // Ek email ka ek hi chalu signup. GSTIN aur mobile yahan unique nahi, warna adhoora signup unhe rok leta
            builder.HasIndex(x => x.Email)
                .IsUnique()
                .HasFilter("[ConsumedOn] IS NULL")
                .HasDatabaseName(DbIndexes.PendingSignupOpen);
        }
    }
}
