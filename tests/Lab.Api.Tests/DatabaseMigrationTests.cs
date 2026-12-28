using Lab.Domain.Configurations;
using Lab.Persistence.Context;
using Lab.Persistence.Service;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Lab.Api.Tests;

public class DatabaseMigrationTests
{
    [Fact]
    public async Task PendingMigrations_AreAppliedOnce_AndDataStays()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        await using (var first = new SampleContext(connection))
            Assert.Equal(["001_Labs", "002_LabCity"], await first.ApplyPendingMigrationsAsync(NullLogger.Instance));

        await using var restart = new SampleContext(connection);
        await restart.Database.ExecuteSqlRawAsync("INSERT INTO Labs (Id, City) VALUES (1, 'Pune')");
        Assert.Empty(await restart.ApplyPendingMigrationsAsync(NullLogger.Instance));
        Assert.Equal(["Pune"], await restart.Database.SqlQueryRaw<string>("SELECT City AS Value FROM Labs").ToListAsync());
    }

    [Fact]
    public async Task FailedMigration_IsNotHidden_AndStaysPending()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        await using var db = new SampleContext(connection);
        // Table pehle se hai, isliye 001 fail hogi
        await db.Database.ExecuteSqlRawAsync("CREATE TABLE Labs (Id INTEGER)");

        await Assert.ThrowsAnyAsync<Exception>(() => db.ApplyPendingMigrationsAsync(NullLogger.Instance));
        Assert.Equal(["001_Labs", "002_LabCity"], await db.Database.GetPendingMigrationsAsync());
    }

    // Entity badli par migration nahi bani -> MigrateAsync error deta hai aur API start hi nahi hoti
    [Fact]
    public void EveryEntityChange_HasItsMigration()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer("Server=unused").Options;
        // Migrations dbo schema par bani hain
        using var db = new ApplicationDbContext(options, Options.Create(new ConnectionStrings { DefaultSchema = "dbo" }),
            new CurrentUserService(new HttpContextAccessor()));
        Assert.False(db.Database.HasPendingModelChanges());
    }

    private sealed class SampleContext(SqliteConnection connection) : DbContext
    {
        protected override void OnConfiguring(DbContextOptionsBuilder options) => options
            .UseSqlite(connection)
            .ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning));
    }

    [DbContext(typeof(SampleContext)), Migration("001_Labs")]
    private sealed class Labs : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder) =>
            migrationBuilder.Sql("CREATE TABLE Labs (Id INTEGER PRIMARY KEY)");
    }

    [DbContext(typeof(SampleContext)), Migration("002_LabCity")]
    private sealed class LabCity : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder) =>
            migrationBuilder.Sql("ALTER TABLE Labs ADD COLUMN City TEXT");
    }
}
