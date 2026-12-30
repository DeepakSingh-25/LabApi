using Lab.Application.Interfaces.IService;
using Lab.Domain.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Extensions.Options;

namespace Lab.Persistence.Context
{
    // Asli database: PostgreSQL (Neon). ApplicationDbContext saaf model hai, tests usi ko SQLite par chalate hain
    public class PostgresDbContext(
        DbContextOptions<PostgresDbContext> options,
        IOptions<ConnectionStrings> connectionStrings,
        ICurrentUserService currentUser)
        : ApplicationDbContext(options, connectionStrings, currentUser)
    {
        // timestamptz sirf UTC leta hai; app mein har samay UTC hi hai
        private static readonly ValueConverter<DateTime, DateTime> Utc = new(
            v => v.Kind == DateTimeKind.Local ? v.ToUniversalTime() : DateTime.SpecifyKind(v, DateTimeKind.Utc),
            v => v);

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // "dbo" SQL Server ka hai; yahan tables default (public) schema mein
            builder.HasDefaultSchema(null);
            builder.HasPostgresExtension("citext");

            foreach (var entityType in builder.Model.GetEntityTypes())
            {
                foreach (var property in entityType.GetProperties())
                {
                    // SQL Server chhote-bade akshar ek maanta hai (search, unique name); citext yahan wahi karta hai
                    if (property.ClrType == typeof(string) && !property.Name.EndsWith("Hash", StringComparison.Ordinal))
                        property.SetColumnType("citext");
                    else if (property.ClrType == typeof(DateTime) || property.ClrType == typeof(DateTime?))
                        property.SetValueConverter(Utc);
                }

                // Configurations/ ke filter SQL Server ki bhasha mein hain: [IsDeleted] = 0 -> "IsDeleted" = FALSE
                foreach (var index in entityType.GetIndexes())
                {
                    if (index.GetFilter() is { } filter)
                        index.SetFilter(filter.Replace('[', '"').Replace(']', '"').Replace("= 0", "= FALSE"));
                }
            }
        }
    }
}
