using Lab.Api.Tests.Support;
using Lab.Domain.Constants;
using Lab.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Lab.Api.Tests;

[Collection(EndpointCollection.Name)]
public class TestCategoryEndpointTests
{
    private const string Url = "/api/tests/categories";

    [Fact]
    public async Task AddEditDelete_FullCycle()
    {
        using var factory = new ApiFactory();
        var owner = await ClientAsync(factory, 401);

        var (addStatus, added) = await SendAsync(owner, HttpMethod.Post, Url,
            new { code = " hem ", name = " Hematology ", description = "  ", isActive = true });
        Assert.Equal(HttpStatusCode.Created, addStatus);
        var row = added.GetProperty("response");
        Assert.Equal("HEM", row.GetProperty("code").GetString());
        Assert.Equal("Hematology", row.GetProperty("name").GetString());
        Assert.Equal(JsonValueKind.Null, row.GetProperty("description").ValueKind);
        var url = $"{Url}/{row.GetProperty("id").GetGuid()}";

        // Apna hi code dobara bhejna duplicate nahi hai
        var (editStatus, _) = await SendAsync(owner, HttpMethod.Put, url,
            new { code = "HEM", name = "Blood tests", description = "CBC, ESR", isActive = false });
        Assert.Equal(HttpStatusCode.OK, editStatus);
        var only = Assert.Single(await ListAsync(owner));
        Assert.Equal("Blood tests", only.GetProperty("name").GetString());
        Assert.False(only.GetProperty("isActive").GetBoolean());

        Assert.Equal(HttpStatusCode.OK, (await SendAsync(owner, HttpMethod.Delete, url)).Status);
        Assert.Empty(await ListAsync(owner));
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(owner, HttpMethod.Delete, url)).Status);

        // Delete hui category ka code dobara use ho sakta hai, aur purani row DB mein rehti hai
        Assert.Equal(HttpStatusCode.Created, (await AddAsync(owner, "HEM", "Hematology")).Status);
        using var db = factory.OpenDb();
        Assert.Equal(2, await db.Set<TestCategory>().IgnoreQueryFilters().CountAsync());
    }

    [Fact]
    public async Task Duplicate_CodeOrName_Returns409()
    {
        using var factory = new ApiFactory();
        var owner = await ClientAsync(factory, 402);
        await AddAsync(owner, "HEM", "Hematology");
        var (_, bio) = await AddAsync(owner, "BIO", "Biochemistry");

        var (codeStatus, codeRoot) = await AddAsync(owner, "hem", "Other");
        var (nameStatus, nameRoot) = await AddAsync(owner, "OTH", "Hematology");
        var (editStatus, _) = await SendAsync(owner, HttpMethod.Put,
            $"{Url}/{bio.GetProperty("response").GetProperty("id").GetGuid()}", new { code = "HEM", name = "Biochemistry" });

        Assert.Equal(HttpStatusCode.Conflict, codeStatus);
        Assert.Equal("This category code is already in use.", codeRoot.GetProperty("error").GetString());
        Assert.Equal(HttpStatusCode.Conflict, nameStatus);
        Assert.Equal("This category name is already in use.", nameRoot.GetProperty("error").GetString());
        Assert.Equal(HttpStatusCode.Conflict, editStatus);
    }

    [Fact]
    public async Task OtherLab_CannotSeeOrChange_AndMayUseSameCode()
    {
        using var factory = new ApiFactory();
        var labA = await ClientAsync(factory, 403);
        var labB = await ClientAsync(factory, 404);
        var (_, added) = await AddAsync(labA, "HEM", "Hematology");
        var url = $"{Url}/{added.GetProperty("response").GetProperty("id").GetGuid()}";

        Assert.Empty(await ListAsync(labB));
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(labB, HttpMethod.Put, url, new { code = "X", name = "X" })).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(labB, HttpMethod.Delete, url)).Status);
        Assert.Equal(HttpStatusCode.Created, (await AddAsync(labB, "HEM", "Hematology")).Status);
        Assert.Equal("Hematology", Assert.Single(await ListAsync(labA)).GetProperty("name").GetString());
    }

    [Theory]
    [InlineData("", "Hematology", "Category Code is required")]
    [InlineData("A B", "Hematology", "Category Code can have only letters, numbers and hyphens")]
    [InlineData("HEM", " ", "Category Name is required")]
    public async Task InvalidInput_Returns400(string code, string name, string error)
    {
        using var factory = new ApiFactory();
        var owner = await ClientAsync(factory, 405);

        var (status, root) = await AddAsync(owner, code, name);

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal(error, root.GetProperty("error").GetString());
    }

    [Theory]
    [InlineData(Roles.LabTechnician, HttpStatusCode.OK)]
    [InlineData(Roles.Pathologist, HttpStatusCode.OK)]
    [InlineData(Roles.Receptionist, HttpStatusCode.Forbidden)]
    [InlineData(Roles.Accountant, HttpStatusCode.Forbidden)]
    public async Task OtherRoles_NeverChange_AndOnlyLabRolesView(string role, HttpStatusCode view)
    {
        using var factory = new ApiFactory();
        var client = await ClientAsync(factory, 406, role);

        Assert.Equal(view, (await SendAsync(client, HttpMethod.Post, $"{Url}/search", new { })).Status);
        Assert.Equal(HttpStatusCode.Forbidden, (await AddAsync(client, "HEM", "Hematology")).Status);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(client, HttpMethod.Put, $"{Url}/{Guid.NewGuid()}", new { code = "X", name = "X" })).Status);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(client, HttpMethod.Delete, $"{Url}/{Guid.NewGuid()}")).Status);
    }

    [Fact]
    public async Task NoLogin_Returns401()
    {
        using var factory = new ApiFactory();
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(factory.CreateApiClient(), HttpMethod.Post, $"{Url}/search", new { })).Status);
    }

    private static Task<(HttpStatusCode Status, JsonElement Root)> AddAsync(HttpClient client, string code, string name) =>
        SendAsync(client, HttpMethod.Post, Url, new { code, name });

    private static async Task<List<JsonElement>> ListAsync(HttpClient client)
    {
        var (status, root) = await SendAsync(client, HttpMethod.Post, $"{Url}/search", new { take = 100 });
        Assert.Equal(HttpStatusCode.OK, status);
        return [.. root.GetProperty("response").GetProperty("data").EnumerateArray()];
    }

    private static async Task<(HttpStatusCode Status, JsonElement Root)> SendAsync(
        HttpClient client, HttpMethod method, string url, object? body = null)
    {
        var req = new HttpRequestMessage(method, url);
        if (body is not null) req.Content = JsonContent.Create(body);
        var res = await client.SendAsync(req);
        return (res.StatusCode, JsonDocument.Parse(await res.Content.ReadAsStringAsync()).RootElement.Clone());
    }

    private static async Task<HttpClient> ClientAsync(ApiFactory factory, int n, string role = Roles.Owner)
    {
        var user = await UserSeeder.SeedAsync(factory, n, u => u.Role = role);
        var client = factory.CreateApiClient();
        var res = await client.PostAsJsonAsync("/api/auth/login",
            new { userId = user.Email, password = UserSeeder.Password, rememberMe = false, captchaId = Guid.NewGuid(), captchaAnswer = "ABCDEF" });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        return client;
    }
}
