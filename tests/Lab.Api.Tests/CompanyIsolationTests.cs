using Lab.Api.Tests.Support;
using Lab.Application.Interfaces.IService;
using Lab.Domain.Common;
using Lab.Domain.Configurations;
using Lab.Domain.Constants;
using Lab.Persistence.Context;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Lab.Api.Tests;

// Ek lab ka data doosri lab ko na dikhe, na badla ja sake
[Collection(EndpointCollection.Name)]
public class CompanyIsolationTests
{
    // Asli modules (Patient, Booking...) abhi nahi hain, isliye rule ek test table par check hota hai
    private sealed class Note : BaseEntity, ICompanyOwned
    {
        public Guid CompanyId { get; set; }
        public string Text { get; set; } = "";
    }

    private sealed class NotesDb(DbContextOptions<ApplicationDbContext> options, ICurrentUserService user)
        : ApplicationDbContext(options, Options.Create(new ConnectionStrings()), user)
    {
        public DbSet<Note> Notes => Set<Note>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            builder.Entity<Note>();
            base.OnModelCreating(builder);
        }
    }

    private sealed record FakeUser(Guid? UserId, Guid? CompanyId) : ICurrentUserService
    {
        public string? Email => UserId is null ? null : "user@lab.test";
        public string? Role => UserId is null ? null : Roles.Owner;
    }

    private sealed class NotesStore : IDisposable
    {
        private readonly SqliteConnection connection = new("DataSource=:memory:");
        public Guid LabA { get; } = Guid.NewGuid();
        public Guid LabB { get; } = Guid.NewGuid();

        public NotesStore()
        {
            connection.Open();
            using var db = As(null, null);
            db.Database.EnsureCreated();
        }

        public NotesDb As(Guid? companyId) => As(Guid.NewGuid(), companyId);
        public NotesDb As(Guid? userId, Guid? companyId) =>
            new(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options, new FakeUser(userId, companyId));

        public async Task<Guid> AddAsync(Guid companyId, string text)
        {
            using var db = As(companyId);
            var note = new Note { Text = text };
            db.Notes.Add(note);
            await db.SaveChangesAsync();
            return note.Id;
        }

        public void Dispose() => connection.Dispose();
    }

    [Fact]
    public async Task Save_FillsCompany_AndEachLabSeesOnlyItsOwnRows()
    {
        using var store = new NotesStore();
        await store.AddAsync(store.LabA, "A");
        var idB = await store.AddAsync(store.LabB, "B");

        using var a = store.As(store.LabA);
        using var b = store.As(store.LabB);

        Assert.Equal(store.LabA, Assert.Single(await a.Notes.ToListAsync()).CompanyId);
        Assert.Equal("B", Assert.Single(await b.Notes.ToListAsync()).Text);
        Assert.Null(await a.Notes.FirstOrDefaultAsync(n => n.Id == idB));
    }

    [Fact]
    public async Task Read_WithoutCompany_SeesNothing()
    {
        using var store = new NotesStore();
        await store.AddAsync(store.LabA, "A");

        using var noCompany = store.As(null);
        using var noLogin = store.As(null, null);

        Assert.Empty(await noCompany.Notes.ToListAsync());
        Assert.Empty(await noLogin.Notes.ToListAsync());
    }

    [Fact]
    public async Task SoftDeletedRow_StaysHiddenFromItsOwnLab()
    {
        using var store = new NotesStore();
        await store.AddAsync(store.LabA, "A");
        using (var db = store.As(store.LabA))
        {
            (await db.Notes.SingleAsync()).IsDeleted = true;
            await db.SaveChangesAsync();
        }

        using var again = store.As(store.LabA);
        Assert.Empty(await again.Notes.ToListAsync());
    }

    [Fact]
    public async Task Save_ForAnotherLab_Throws()
    {
        using var store = new NotesStore();
        var idB = await store.AddAsync(store.LabB, "B");

        using var add = store.As(store.LabA);
        add.Notes.Add(new Note { CompanyId = store.LabB });
        await Assert.ThrowsAsync<InvalidOperationException>(() => add.SaveChangesAsync());

        // Id pata ho aur row seedha attach ki jaaye tab bhi
        using var update = store.As(store.LabA);
        update.Notes.Update(new Note { Id = idB, CompanyId = store.LabB, Text = "changed" });
        await Assert.ThrowsAsync<InvalidOperationException>(() => update.SaveChangesAsync());

        using var move = store.As(store.LabB);
        (await move.Notes.SingleAsync()).CompanyId = store.LabA;
        await Assert.ThrowsAsync<InvalidOperationException>(() => move.SaveChangesAsync());
    }

    [Fact]
    public async Task Save_WithoutCompany_Throws()
    {
        using var store = new NotesStore();
        using var db = store.As(null);
        db.Notes.Add(new Note());

        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task GetUsers_ReturnsOnlyOwnCompany()
    {
        using var factory = new ApiFactory();
        var mine = await UserSeeder.SeedAsync(factory, 301);
        var other = await UserSeeder.SeedAsync(factory, 302);

        var (status, root) = await GetUsersAsync(factory, await LoginAccessAsync(factory, mine.Email));

        Assert.Equal(HttpStatusCode.OK, status);
        var user = Assert.Single(root.GetProperty("response").EnumerateArray());
        Assert.Equal(mine.Email, user.GetProperty("email").GetString());
        Assert.NotEqual(other.Email, user.GetProperty("email").GetString());
    }

    [Fact]
    public async Task GetUsers_NoCompanyLinked_Returns409()
    {
        using var factory = new ApiFactory();
        var user = await UserSeeder.SeedAsync(factory, 303, u => u.CompanyId = null);

        var (status, _) = await GetUsersAsync(factory, await LoginAccessAsync(factory, user.Email));

        Assert.Equal(HttpStatusCode.Conflict, status);
    }

    [Fact]
    public async Task GetUsers_NotAdmin_Returns403()
    {
        using var factory = new ApiFactory();
        var user = await UserSeeder.SeedAsync(factory, 304, u => u.Role = Roles.LabTechnician);

        var (status, _) = await GetUsersAsync(factory, await LoginAccessAsync(factory, user.Email));

        Assert.Equal(HttpStatusCode.Forbidden, status);
    }

    private static async Task<(HttpStatusCode Status, JsonElement Root)> GetUsersAsync(ApiFactory factory, string access)
    {
        var req = new HttpRequestMessage(HttpMethod.Get, "/api/users");
        req.Headers.Add("Cookie", $"{AuthCookies.Access}={access}");
        var res = await factory.CreateApiClient().SendAsync(req);
        return (res.StatusCode, JsonDocument.Parse(await res.Content.ReadAsStringAsync()).RootElement.Clone());
    }

    private static async Task<string> LoginAccessAsync(ApiFactory factory, string email)
    {
        var res = await factory.CreateApiClient().PostAsJsonAsync("/api/auth/login",
            new { userId = email, password = UserSeeder.Password, rememberMe = false, captchaId = Guid.NewGuid(), captchaAnswer = "ABCDEF" });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var header = res.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith(AuthCookies.Access + "=", StringComparison.Ordinal));
        return header.Split(';')[0].Split('=', 2)[1];
    }
}
