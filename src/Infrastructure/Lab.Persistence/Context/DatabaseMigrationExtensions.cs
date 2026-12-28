using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Lab.Persistence.Context
{
    // API start hone par baaki migrations lagana (UnifiedAccess ke TenantMigrationRunner jaisa, yahan ek hi DB hai)
    public static class DatabaseMigrationExtensions
    {
        // Badi table par index banane mein default 30 second kam padte hain; sirf isi context par lagta hai
        private static readonly TimeSpan CommandTimeout = TimeSpan.FromMinutes(30);

        // Fail hone par exception upar jaati hai: adhoore schema par API chalu nahi honi chahiye
        public static async Task<IReadOnlyList<string>> ApplyPendingMigrationsAsync(
            this DbContext db, ILogger logger, CancellationToken cancellationToken = default)
        {
            List<string> pending = [.. await db.Database.GetPendingMigrationsAsync(cancellationToken)];
            if (pending.Count == 0)
            {
                logger.LogInformation("Database migrations are up to date");
                return pending;
            }

            logger.LogInformation("Applying {Count} pending database migration(s): {Migrations}", pending.Count, string.Join(", ", pending));
            db.Database.SetCommandTimeout(CommandTimeout);
            await db.Database.MigrateAsync(cancellationToken);
            logger.LogInformation("Applied {Count} database migration(s)", pending.Count);
            return pending;
        }
    }
}
