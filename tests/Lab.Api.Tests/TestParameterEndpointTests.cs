using Lab.Api.Tests.Support;
using Lab.Domain.Constants;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Lab.Api.Tests;

[Collection(EndpointCollection.Name)]
public class TestParameterEndpointTests
{
    private const string Url = "/api/tests/parameters";
    private const string Tests = "/api/tests";

    [Fact]
    public async Task AddEditDelete_FullCycle_AndTestCount()
    {
        using var factory = new ApiFactory();
        var owner = await ClientAsync(factory, 601);
        var cbc = await AddTestAsync(owner, "CBC");
        var hba = await AddTestAsync(owner, "HBA1C");

        var (addStatus, added) = await SendAsync(owner, HttpMethod.Post, Url,
            new { testId = cbc, name = " Hemoglobin ", unit = " g/dL ", criticalLow = 7, criticalHigh = 20.5m });
        Assert.Equal(HttpStatusCode.Created, addStatus);
        var row = added.GetProperty("response");
        Assert.Equal("Hemoglobin", row.GetProperty("name").GetString());
        Assert.Equal("g/dL", row.GetProperty("unit").GetString());
        Assert.Equal("CBC", row.GetProperty("testName").GetString());
        Assert.Equal(20.5m, row.GetProperty("criticalHigh").GetDecimal());
        Assert.True(row.GetProperty("isActive").GetBoolean());
        var url = $"{Url}/{row.GetProperty("id").GetGuid()}";
        Assert.Equal(1, await CountAsync(owner, cbc));

        // Doosre test mein le jao, limit hatao
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(owner, HttpMethod.Put, url, Body(hba, "Hemoglobin", low: null, high: null))).Status);
        var only = Assert.Single(await ListAsync(owner, Url));
        Assert.Equal("HBA1C", only.GetProperty("testName").GetString());
        Assert.Equal(JsonValueKind.Null, only.GetProperty("criticalLow").ValueKind);
        Assert.Equal(0, await CountAsync(owner, cbc));

        Assert.Equal(HttpStatusCode.OK, (await SendAsync(owner, HttpMethod.Delete, url)).Status);
        Assert.Empty(await ListAsync(owner, Url));
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(owner, HttpMethod.Put, url, Body(hba))).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(owner, HttpMethod.Delete, url)).Status);
    }

    [Fact]
    public async Task List_IsByTest_ThenInTheOrderAdded()
    {
        using var factory = new ApiFactory();
        var owner = await ClientAsync(factory, 602);
        var lipid = await AddTestAsync(owner, "LIPID");
        var cbc = await AddTestAsync(owner, "CBC");
        foreach (var (test, name) in new[] { (lipid, "HDL"), (cbc, "RBC"), (cbc, "Hemoglobin") })
            await SendAsync(owner, HttpMethod.Post, Url, Body(test, name));

        Assert.Equal(["RBC", "Hemoglobin", "HDL"], (await ListAsync(owner, Url)).Select(x => x.GetProperty("name").GetString()));
    }

    [Fact]
    public async Task DeletingATest_TakesOnlyItsOwnParameters()
    {
        using var factory = new ApiFactory();
        var owner = await ClientAsync(factory, 603);
        var cbc = await AddTestAsync(owner, "CBC");
        var lipid = await AddTestAsync(owner, "LIPID");
        var (_, first) = await SendAsync(owner, HttpMethod.Post, Url, Body(cbc));
        await SendAsync(owner, HttpMethod.Post, Url, Body(lipid, "HDL"));

        Assert.Equal(HttpStatusCode.OK, (await SendAsync(owner, HttpMethod.Delete, $"{Tests}/{cbc}")).Status);

        Assert.Equal("HDL", Assert.Single(await ListAsync(owner, Url)).GetProperty("name").GetString());
        // Sirf list se chhupa nahi, sach mein delete hua
        Assert.Equal(HttpStatusCode.NotFound,
            (await SendAsync(owner, HttpMethod.Delete, $"{Url}/{first.GetProperty("response").GetProperty("id").GetGuid()}")).Status);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(owner, HttpMethod.Post, Url, Body(cbc))).Status);
    }

    [Fact]
    public async Task OtherLab_CannotSeeChangeOrUseMyTest()
    {
        using var factory = new ApiFactory();
        var labA = await ClientAsync(factory, 604);
        var labB = await ClientAsync(factory, 605);
        var testA = await AddTestAsync(labA, "CBC");
        var testB = await AddTestAsync(labB, "CBC");
        var (_, added) = await SendAsync(labA, HttpMethod.Post, Url, Body(testA));
        var url = $"{Url}/{added.GetProperty("response").GetProperty("id").GetGuid()}";

        Assert.Empty(await ListAsync(labB, Url));
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(labB, HttpMethod.Put, url, Body(testB))).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(labB, HttpMethod.Delete, url)).Status);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(labB, HttpMethod.Post, Url, Body(testA))).Status);
        Assert.Equal(HttpStatusCode.Created, (await SendAsync(labB, HttpMethod.Post, Url, Body(testB))).Status);
        Assert.Equal(1, await CountAsync(labA, testA));
    }

    [Fact]
    public async Task DuplicateAndInvalidInput_AreRefused()
    {
        using var factory = new ApiFactory();
        var owner = await ClientAsync(factory, 606);
        var cbc = await AddTestAsync(owner, "CBC");
        var lipid = await AddTestAsync(owner, "LIPID");
        await SendAsync(owner, HttpMethod.Post, Url, Body(cbc));

        async Task Refused(object body, HttpStatusCode status, string error)
        {
            var (actual, root) = await SendAsync(owner, HttpMethod.Post, Url, body);
            Assert.Equal(error, root.GetProperty("error").GetString());
            Assert.Equal(status, actual);
        }

        await Refused(Body(cbc), HttpStatusCode.Conflict, "This test already has a parameter with this name.");
        await Refused(Body(null), HttpStatusCode.BadRequest, "Select a test");
        await Refused(Body(cbc, " "), HttpStatusCode.BadRequest, "Parameter Name is required");
        await Refused(Body(cbc, "RBC", low: 5, high: 5), HttpStatusCode.BadRequest, "Critical High must be more than Critical Low");
        await Refused(Body(cbc, "RBC", low: 1.00001m), HttpStatusCode.BadRequest, "Critical Low can have at most 4 decimal places");
        await Refused(Body(cbc, "RBC", low: null, high: 100_000_000), HttpStatusCode.BadRequest, "Critical High is too large");

        // Wahi naam doosre test mein, aur minus limit — dono sahi
        Assert.Equal(HttpStatusCode.Created, (await SendAsync(owner, HttpMethod.Post, Url, Body(lipid, low: -10, high: null))).Status);
    }

    [Theory]
    [InlineData(Roles.Pathologist, HttpStatusCode.OK)]
    [InlineData(Roles.Accountant, HttpStatusCode.Forbidden)]
    public async Task OtherRoles_NeverChange_AndOnlyLabRolesView(string role, HttpStatusCode view)
    {
        using var factory = new ApiFactory();
        var client = await ClientAsync(factory, 607, role);

        Assert.Equal(view, (await SendAsync(client, HttpMethod.Post, $"{Url}/search", new { })).Status);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(client, HttpMethod.Post, Url, Body(Guid.NewGuid()))).Status);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(client, HttpMethod.Put, $"{Url}/{Guid.NewGuid()}", Body(Guid.NewGuid()))).Status);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(client, HttpMethod.Delete, $"{Url}/{Guid.NewGuid()}")).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(factory.CreateApiClient(), HttpMethod.Post, $"{Url}/search", new { })).Status);
    }

    private static object Body(Guid? testId, string name = "Hemoglobin", decimal? low = 7, decimal? high = 20) =>
        new { testId, name, unit = "g/dL", criticalLow = low, criticalHigh = high };

    // Pehli baar category bhi banata hai
    private static async Task<Guid> AddTestAsync(HttpClient client, string code)
    {
        var categories = await ListAsync(client, "/api/tests/categories");
        var categoryId = categories.Count > 0
            ? categories[0].GetProperty("id").GetGuid()
            : await AddAsync(client, "/api/tests/categories", new { code = "GEN", name = "General" });
        return await AddAsync(client, Tests, new { code, name = code, categoryId, sampleType = "Whole Blood", price = 100 });
    }

    private static async Task<Guid> AddAsync(HttpClient client, string url, object body)
    {
        var (status, root) = await SendAsync(client, HttpMethod.Post, url, body);
        Assert.Equal(HttpStatusCode.Created, status);
        return root.GetProperty("response").GetProperty("id").GetGuid();
    }

    private static async Task<int> CountAsync(HttpClient client, Guid testId) =>
        (await ListAsync(client, Tests)).Single(x => x.GetProperty("id").GetGuid() == testId).GetProperty("parameterCount").GetInt32();

    private static async Task<List<JsonElement>> ListAsync(HttpClient client, string url)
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
