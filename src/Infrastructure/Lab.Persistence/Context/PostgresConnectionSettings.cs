using Lab.Domain.Configurations;
using Npgsql;

namespace Lab.Persistence.Context;

public static class PostgresConnectionSettings
{
    public static string ImportedSchema(ConnectionStrings settings) =>
        string.IsNullOrWhiteSpace(settings.DefaultSchema) ? "dbo" : settings.DefaultSchema;

    public static string Build(ConnectionStrings settings)
    {
        var connection = settings.DefaultConnection ?? string.Empty;
        if (!settings.UseImportedSqlServerSchema) return connection;
        var builder = new NpgsqlConnectionStringBuilder(connection);
        using var identifiers = new NpgsqlCommandBuilder();
        builder.SearchPath = identifiers.QuoteIdentifier(ImportedSchema(settings));
        return builder.ConnectionString;
    }
}
