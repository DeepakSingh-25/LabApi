using Lab.Application.Interfaces.IService;
using Lab.Domain.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.EntityFrameworkCore.Infrastructure;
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

        private static readonly ValueConverter<DateTime, DateTime> ImportedUtc = new(
            v => DateTime.SpecifyKind(v.Kind == DateTimeKind.Local ? v.ToUniversalTime() : v, DateTimeKind.Unspecified),
            v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

        public string? ImportedSchema => connectionStrings.Value.UseImportedSqlServerSchema
            ? PostgresConnectionSettings.ImportedSchema(connectionStrings.Value) : null;

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            base.OnConfiguring(optionsBuilder);
            optionsBuilder.ReplaceService<IModelCacheKeyFactory, PostgresSchemaModelCacheKeyFactory>();
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // "dbo" SQL Server ka hai; yahan tables default (public) schema mein
            builder.HasDefaultSchema(ImportedSchema);
            if (ImportedSchema is null) builder.HasPostgresExtension("citext");

            foreach (var entityType in builder.Model.GetEntityTypes())
            {
                foreach (var property in entityType.GetProperties())
                {
                    // SQL Server chhote-bade akshar ek maanta hai (search, unique name); citext yahan wahi karta hai
                    if (ImportedSchema is not null && property.ClrType == typeof(string))
                        property.SetColumnType(property.GetMaxLength() is { } length ? $"character varying({length})" : "text");
                    else if (property.ClrType == typeof(string) && !property.Name.EndsWith("Hash", StringComparison.Ordinal))
                        property.SetColumnType("citext");
                    else if (property.ClrType == typeof(DateTime) || property.ClrType == typeof(DateTime?))
                    {
                        property.SetValueConverter(ImportedSchema is null ? Utc : ImportedUtc);
                        if (ImportedSchema is not null) property.SetColumnType("timestamp without time zone");
                    }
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

    public sealed class PostgresSchemaModelCacheKeyFactory : IModelCacheKeyFactory
    {
        public object Create(DbContext context, bool designTime) => context is PostgresDbContext postgres
            ? (context.GetType(), postgres.ImportedSchema, designTime)
            : (object)(context.GetType(), designTime);
    }
}
