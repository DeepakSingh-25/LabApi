using Lab.Api.Tests.Support;
using Lab.Domain.Constants;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Lab.Api.Tests;

[Collection(EndpointCollection.Name)]
public class PackageEndpointTests
{
    private const string Url = "/api/packages";

    [Fact]
    public async Task AddEditDelete_FullCycle_WithItsTests()
    {
        using var factory = new ApiFactory();
        var owner = await ClientAsync(factory, 911);
        var cbc = await AddTestAsync(owner, "CBC", 350.50m);
        var tsh = await AddTestAsync(owner, "TSH", 400);
        var lipid = await AddTestAsync(owner, "LIPID", 900);

        var (addStatus, added) = await SendAsync(owner, HttpMethod.Post, Url, new
        {
            code = " pkg-full ", name = " Full Body ", price = 599.50m, validityDays = 30, description = " ", testIds = new[] { tsh, cbc, tsh }
        });
        Assert.Equal(HttpStatusCode.Created, addStatus);
        var row = added.GetProperty("response");
        Assert.Equal("PKG-FULL", row.GetProperty("code").GetString());
        Assert.Equal("Full Body", row.GetProperty("name").GetString());
        Assert.Equal(599.50m, row.GetProperty("price").GetDecimal());
        Assert.Equal(30, row.GetProperty("validityDays").GetInt32());
        Assert.Equal(JsonValueKind.Null, row.GetProperty("description").ValueKind);
        Assert.Equal("CBC,TSH", Codes(row));
        var url = $"{Url}/{row.GetProperty("id").GetGuid()}";

        // Ek test hatao, ek jodo, ek rehne do
        var (editStatus, edited) = await SendAsync(owner, HttpMethod.Put, url, Body([cbc, lipid]));
        Assert.Equal(HttpStatusCode.OK, editStatus);
        Assert.Equal("CBC,LIPID", Codes(edited.GetProperty("response")));
        var only = Assert.Single(await ListAsync(owner));
        Assert.Equal("CBC,LIPID", Codes(only));
        Assert.Equal(350.50m, only.GetProperty("tests")[0].GetProperty("price").GetDecimal());

        Assert.Equal(HttpStatusCode.OK, (await SendAsync(owner, HttpMethod.Delete, url)).Status);
        Assert.Empty(await ListAsync(owner));
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(owner, HttpMethod.Put, url, Body([cbc]))).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(owner, HttpMethod.Delete, url)).Status);
        // Delete hue package ka code aur naam phir se mil jaata hai
        Assert.Equal(HttpStatusCode.Created, (await SendAsync(owner, HttpMethod.Post, Url, Body([cbc]))).Status);
    }

    [Fact]
    public async Task TestInAPackage_CannotBeDeleted()
    {
        using var factory = new ApiFactory();
        var owner = await ClientAsync(factory, 912);
        var cbc = await AddTestAsync(owner, "CBC");
        var (_, added) = await SendAsync(owner, HttpMethod.Post, Url, Body([cbc]));

        var (blocked, root) = await SendAsync(owner, HttpMethod.Delete, $"/api/tests/{cbc}");
        Assert.Equal(HttpStatusCode.Conflict, blocked);
        Assert.Equal("This test is in 1 package. Remove it from there first.", root.GetProperty("error").GetString());

        await SendAsync(owner, HttpMethod.Delete, $"{Url}/{added.GetProperty("response").GetProperty("id").GetGuid()}");
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(owner, HttpMethod.Delete, $"/api/tests/{cbc}")).Status);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(owner, HttpMethod.Post, Url, Body([cbc]))).Status);
    }

    [Fact]
    public async Task InactiveTest_MayStay_ButNotBeAdded()
    {
        using var factory = new ApiFactory();
        var owner = await ClientAsync(factory, 913);
        var cbc = await AddTestAsync(owner, "CBC");
        var (_, added) = await SendAsync(owner, HttpMethod.Post, Url, Body([cbc]));
        var url = $"{Url}/{added.GetProperty("response").GetProperty("id").GetGuid()}";
        var row = Assert.Single(await ListAsync(owner, "/api/tests"));
        await SendAsync(owner, HttpMethod.Put, $"/api/tests/{cbc}", new
        {
            code = "CBC", name = "CBC test", categoryId = row.GetProperty("categoryId").GetGuid(), sampleType = "Serum", price = 100, isActive = false
        });

        Assert.Equal(HttpStatusCode.OK, (await SendAsync(owner, HttpMethod.Put, url, Body([cbc]))).Status);
        Assert.False(Assert.Single(await ListAsync(owner)).GetProperty("tests")[0].GetProperty("isActive").GetBoolean());
        var (status, root) = await SendAsync(owner, HttpMethod.Post, Url, Body([cbc], "NEW", "New"));
        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal("CBC test is inactive and can't be added to a package.", root.GetProperty("error").GetString());
    }

    [Fact]
    public async Task DuplicatesAndInvalidInput_AreRefused()
    {
        using var factory = new ApiFactory();
        var owner = await ClientAsync(factory, 914);
        var cbc = await AddTestAsync(owner, "CBC");
        await SendAsync(owner, HttpMethod.Post, Url, Body([cbc]));

        async Task Refused(object body, string error, HttpStatusCode code = HttpStatusCode.BadRequest)
        {
            var (status, root) = await SendAsync(owner, HttpMethod.Post, Url, body);
            Assert.Equal(error, root.GetProperty("error").GetString());
            Assert.Equal(code, status);
        }

        await Refused(Body([cbc], "pkg-full", "Other"), "This package code is already in use.", HttpStatusCode.Conflict);
        await Refused(Body([cbc], "OTHER", "Full Body"), "This package name is already in use.", HttpStatusCode.Conflict);
        await Refused(Body([], "A", "A"), "Select at least one test");
        await Refused(new { code = "A", name = "A", price = 1 }, "Select at least one test");
        await Refused(Body([cbc], "A B", "A"), "Package Code can have only letters, numbers and hyphens");
        await Refused(Body([cbc], "A", "A", price: 1.234m), "Price can have at most 2 decimal places");
        await Refused(Body([cbc], "A", "A", price: null), "Price is required");
        await Refused(Body([cbc], "A", "A", days: 0), "Validity must be from 1 to 3650 days");
        Assert.Single(await ListAsync(owner));
    }

    [Fact]
    public async Task OtherLab_CannotSeeChangeOrUseItsTests()
    {
        using var factory = new ApiFactory();
        var labA = await ClientAsync(factory, 915);
        var labB = await ClientAsync(factory, 916);
        var testA = await AddTestAsync(labA, "CBC");
        var testB = await AddTestAsync(labB, "CBC");
        var (_, added) = await SendAsync(labA, HttpMethod.Post, Url, Body([testA]));
        var url = $"{Url}/{added.GetProperty("response").GetProperty("id").GetGuid()}";

        Assert.Empty(await ListAsync(labB));
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(labB, HttpMethod.Put, url, Body([testB]))).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(labB, HttpMethod.Delete, url)).Status);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(labB, HttpMethod.Post, Url, Body([testA]))).Status);
        Assert.Equal(HttpStatusCode.Created, (await SendAsync(labB, HttpMethod.Post, Url, Body([testB]))).Status);
    }

    [Theory]
    [InlineData(Roles.Receptionist, HttpStatusCode.OK)]
    [InlineData(Roles.LabTechnician, HttpStatusCode.Forbidden)]
    [InlineData(Roles.Accountant, HttpStatusCode.Forbidden)]
    public async Task OtherRoles_MayOnlyLook(string role, HttpStatusCode view)
    {
        using var factory = new ApiFactory();
        var client = await ClientAsync(factory, 917, role);

        Assert.Equal(view, (await SendAsync(client, HttpMethod.Post, $"{Url}/search", new { })).Status);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(client, HttpMethod.Post, Url, Body([Guid.NewGuid()]))).Status);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(client, HttpMethod.Put, $"{Url}/{Guid.NewGuid()}", Body([Guid.NewGuid()]))).Status);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(client, HttpMethod.Delete, $"{Url}/{Guid.NewGuid()}")).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(factory.CreateApiClient(), HttpMethod.Post, $"{Url}/search", new { })).Status);
    }

    private static object Body(Guid[] testIds, string code = "PKG-FULL", string name = "Full Body", decimal? price = 500, int? days = null) =>
        new { code, name, price, validityDays = days, testIds };

    private static string Codes(JsonElement package) =>
        string.Join(',', package.GetProperty("tests").EnumerateArray().Select(x => x.GetProperty("code").GetString()));

    private static async Task<Guid> AddTestAsync(HttpClient client, string code, decimal price = 100)
    {
        var categories = await ListAsync(client, "/api/tests/categories");
        var categoryId = categories.Count > 0
            ? categories[0].GetProperty("id").GetGuid()
            : (await SendAsync(client, HttpMethod.Post, "/api/tests/categories", new { code = "HEM", name = "Hematology" }))
                .Root.GetProperty("response").GetProperty("id").GetGuid();
        var (status, root) = await SendAsync(client, HttpMethod.Post, "/api/tests",
            new { code, name = $"{code} test", categoryId, sampleType = "Serum", price });
        Assert.Equal(HttpStatusCode.Created, status);
        return root.GetProperty("response").GetProperty("id").GetGuid();
    }

    private static async Task<List<JsonElement>> ListAsync(HttpClient client, string url = Url)
    {
        var (status, root) = await SendAsync(client, HttpMethod.Post, $"{url}/search", new { take = 100 });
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
