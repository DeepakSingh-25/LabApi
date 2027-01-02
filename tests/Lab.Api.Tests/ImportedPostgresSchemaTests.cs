using Lab.Application.Interfaces.IService;
using Lab.Domain.Configurations;
using Lab.Domain.Entities;
using Lab.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NSubstitute;
using Npgsql;

namespace Lab.Api.Tests;

public class ImportedPostgresSchemaTests
{
    private static PostgresDbContext Context(bool imported) => new(
        new DbContextOptionsBuilder<PostgresDbContext>().UseNpgsql("Host=localhost;Database=model_test").Options,
        Options.Create(new ConnectionStrings { DefaultSchema = "dbo", UseImportedSqlServerSchema = imported }),
        Substitute.For<ICurrentUserService>());

    [Fact]
    public void ImportedAccountQueriesUseDboAndCacheSeparatelyFromPublic()
    {
        using var original = Context(false);
        using var imported = Context(true);
        Assert.Null(original.Model.FindEntityType(typeof(User))!.GetSchema());
        Assert.Equal("dbo", imported.Model.FindEntityType(typeof(User))!.GetSchema());
        Assert.Contains("dbo.tb_users", imported.Users.Where(u => u.Email == "account@example.test").ToQueryString());
    }

    [Fact]
    public void ImportedUtcTimestampsRoundTripThroughTimezoneFreeStorage()
    {
        using var context = Context(true);
        var property = context.Model.FindEntityType(typeof(User))!.FindProperty(nameof(User.CreatedOn))!;
        Assert.Equal("timestamp without time zone", property.GetColumnType());
        var converter = property.GetValueConverter()!;
        var utc = new DateTime(2027, 1, 2, 10, 30, 0, DateTimeKind.Utc);
        var stored = Assert.IsType<DateTime>(converter.ConvertToProvider(utc));
        Assert.Equal(DateTimeKind.Unspecified, stored.Kind);
        Assert.Equal(utc.Ticks, stored.Ticks);
        var restored = Assert.IsType<DateTime>(converter.ConvertFromProvider(stored));
        Assert.Equal(DateTimeKind.Utc, restored.Kind);
        Assert.Equal(utc, restored);
    }

    [Fact]
    public void BothConnectionConsumersUseOnlyImportedSchema()
    {
        var settings = new ConnectionStrings { DefaultConnection = "Host=localhost;Database=model_test", DefaultSchema = "dbo", UseImportedSqlServerSchema = true };
        var expected = new NpgsqlConnectionStringBuilder(PostgresConnectionSettings.Build(settings));
        using var dapper = new DapperDbContext(Options.Create(settings)).CreateConnection();
        var actual = new NpgsqlConnectionStringBuilder(dapper.ConnectionString);
        Assert.Equal("\"dbo\"", expected.SearchPath);
        Assert.Equal(expected.SearchPath, actual.SearchPath);
    }
}
