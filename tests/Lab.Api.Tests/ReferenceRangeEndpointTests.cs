using Lab.Api.Tests.Support;
using Lab.Domain.Constants;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Lab.Api.Tests;

[Collection(EndpointCollection.Name)]
public class ReferenceRangeEndpointTests
{
    private const string Url = "/api/tests/reference-ranges";
    private const string Parameters = "/api/tests/parameters";
    private const string Tests = "/api/tests";

    [Fact]
    public async Task AddEditDelete_FullCycle_AndParameterCount()
    {
        using var factory = new ApiFactory();
        var owner = await ClientAsync(factory, 701);
        var (_, hb) = await AddParameterAsync(owner, "CBC", "Hemoglobin");

        var (addStatus, added) = await SendAsync(owner, HttpMethod.Post, Url, Body(hb, "Male", 18, null, 13, 17.5m));
        Assert.Equal(HttpStatusCode.Created, addStatus);
        var row = added.GetProperty("response");
        Assert.Equal("Male", row.GetProperty("gender").GetString());
        Assert.Equal(JsonValueKind.Null, row.GetProperty("ageTo").ValueKind);
        Assert.Equal(17.5m, row.GetProperty("maxValue").GetDecimal());
        var url = $"{Url}/{row.GetProperty("id").GetGuid()}";
        Assert.Equal(1, await CountAsync(owner, hb));

        // Khud se overlap nahi ginna
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(owner, HttpMethod.Put, url, Body(hb, "Male", 13, null, null, 17))).Status);
        var only = Assert.Single(await ListAsync(owner, Url));
        Assert.Equal(13, only.GetProperty("ageFrom").GetInt32());
        Assert.Equal(JsonValueKind.Null, only.GetProperty("minValue").ValueKind);

        Assert.Equal(HttpStatusCode.OK, (await SendAsync(owner, HttpMethod.Delete, url)).Status);
        Assert.Equal(0, await CountAsync(owner, hb));
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(owner, HttpMethod.Put, url, Body(hb))).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(owner, HttpMethod.Delete, url)).Status);
        // Delete ke baad wahi range phir se ban sakti hai
        Assert.Equal(HttpStatusCode.Created, (await SendAsync(owner, HttpMethod.Post, Url, Body(hb, "Male", 13, null))).Status);
    }

    [Fact]
    public async Task OnePatient_NeverGetsTwoRanges()
    {
        using var factory = new ApiFactory();
        var owner = await ClientAsync(factory, 702);
        var (_, hb) = await AddParameterAsync(owner, "CBC", "Hemoglobin");
        var (_, hba1c) = await AddParameterAsync(owner, "HBA1C", "HbA1c");
        await SendAsync(owner, HttpMethod.Post, Url, Body(hb, "Male", 18, null));
        var (_, female) = await SendAsync(owner, HttpMethod.Post, Url, Body(hb, "Female", 18, null));
        Assert.Equal(HttpStatusCode.Created, (await SendAsync(owner, HttpMethod.Post, Url, Body(hb, "All", 0, 17))).Status);
        Assert.Equal(HttpStatusCode.Created, (await SendAsync(owner, HttpMethod.Post, Url, Body(hba1c))).Status);

        var (status, root) = await SendAsync(owner, HttpMethod.Post, Url, Body(hb, "Male", 60, null));
        Assert.Equal(HttpStatusCode.Conflict, status);
        Assert.Equal("This overlaps the range for Male, 18 years and above. Change the age or gender.", root.GetProperty("error").GetString());

        // Edit karke bhi nahi
        var url = $"{Url}/{female.GetProperty("response").GetProperty("id").GetGuid()}";
        Assert.Equal(HttpStatusCode.Conflict, (await SendAsync(owner, HttpMethod.Put, url, Body(hb, "Female", 17, null))).Status);
        Assert.Equal(4, (await ListAsync(owner, Url)).Count);
    }

    [Fact]
    public async Task DeletingAParameterOrTest_TakesOnlyItsOwnRanges()
    {
        using var factory = new ApiFactory();
        var owner = await ClientAsync(factory, 703);
        var (_, tsh) = await AddParameterAsync(owner, "TSH", "TSH");
        var (cbc, hb) = await AddParameterAsync(owner, "CBC", "Hemoglobin");
        var (_, hdl) = await AddParameterAsync(owner, "LIPID", "HDL");
        foreach (var id in new[] { tsh, hb, hdl })
            await SendAsync(owner, HttpMethod.Post, Url, Body(id));

        await SendAsync(owner, HttpMethod.Delete, $"{Parameters}/{tsh}");
        Assert.Equal(2, (await ListAsync(owner, Url)).Count);

        await SendAsync(owner, HttpMethod.Delete, $"{Tests}/{cbc}");
        Assert.Equal(hdl, Assert.Single(await ListAsync(owner, Url)).GetProperty("parameterId").GetGuid());
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(owner, HttpMethod.Post, Url, Body(hb))).Status);
    }

    [Fact]
    public async Task OtherLab_CannotSeeChangeOrUseMyParameter()
    {
        using var factory = new ApiFactory();
        var labA = await ClientAsync(factory, 704);
        var labB = await ClientAsync(factory, 705);
        var (_, hbA) = await AddParameterAsync(labA, "CBC", "Hemoglobin");
        var (_, hbB) = await AddParameterAsync(labB, "CBC", "Hemoglobin");
        var (_, added) = await SendAsync(labA, HttpMethod.Post, Url, Body(hbA));
        var url = $"{Url}/{added.GetProperty("response").GetProperty("id").GetGuid()}";

        Assert.Empty(await ListAsync(labB, Url));
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(labB, HttpMethod.Put, url, Body(hbB))).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(labB, HttpMethod.Delete, url)).Status);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(labB, HttpMethod.Post, Url, Body(hbA))).Status);
        Assert.Equal(HttpStatusCode.Created, (await SendAsync(labB, HttpMethod.Post, Url, Body(hbB))).Status);
        Assert.Equal(1, await CountAsync(labA, hbA));
    }

    [Fact]
    public async Task InvalidInput_IsRefused()
    {
        using var factory = new ApiFactory();
        var owner = await ClientAsync(factory, 706);
        var (_, hb) = await AddParameterAsync(owner, "CBC", "Hemoglobin");

        async Task Refused(object body, string error)
        {
            var (status, root) = await SendAsync(owner, HttpMethod.Post, Url, body);
            Assert.Equal(error, root.GetProperty("error").GetString());
            Assert.Equal(HttpStatusCode.BadRequest, status);
        }

        await Refused(Body(null), "Select a parameter");
        await Refused(Body(hb, "Unknown"), "Select a valid Gender");
        await Refused(Body(hb, unit: "Weeks"), "Select days, months or years");
        await Refused(Body(hb, from: null), "Age From is required");
        await Refused(Body(hb, from: 151), "Age must be between 0 and 150 years");
        await Refused(Body(hb, from: 10, to: 9), "Age To can't be less than Age From");
        await Refused(Body(hb, min: null, max: null), "Enter a minimum, a maximum or both");
        await Refused(Body(hb, min: 17, max: 13), "Maximum must be more than Minimum");
        await Refused(Body(hb, min: 1.00001m), "Minimum can have at most 4 decimal places");
        await Refused(Body(hb, low: 13), "Critical Low must be below the normal range");
        await Refused(Body(hb, min: null, max: 17, low: 18), "Critical Low must be below the normal range");
        await Refused(Body(hb, high: 16), "Critical High must be above the normal range");
        Assert.Empty(await ListAsync(owner, Url));

        Assert.Equal(HttpStatusCode.Created, (await SendAsync(owner, HttpMethod.Post, Url, Body(hb, low: 7, high: 20))).Status);
    }

    [Theory]
    [InlineData(Roles.LabTechnician, HttpStatusCode.OK)]
    [InlineData(Roles.InventoryManager, HttpStatusCode.Forbidden)]
    public async Task OtherRoles_NeverChange_AndOnlyLabRolesView(string role, HttpStatusCode view)
    {
        using var factory = new ApiFactory();
        var client = await ClientAsync(factory, 707, role);

        Assert.Equal(view, (await SendAsync(client, HttpMethod.Post, $"{Url}/search", new { })).Status);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(client, HttpMethod.Post, Url, Body(Guid.NewGuid()))).Status);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(client, HttpMethod.Put, $"{Url}/{Guid.NewGuid()}", Body(Guid.NewGuid()))).Status);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(client, HttpMethod.Delete, $"{Url}/{Guid.NewGuid()}")).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(factory.CreateApiClient(), HttpMethod.Post, $"{Url}/search", new { })).Status);
    }

    private static object Body(Guid? parameterId, string gender = "All", int? from = 0, int? to = null,
        decimal? min = 13, decimal? max = 17, string unit = "Years", decimal? low = null, decimal? high = null) =>
        new { parameterId, gender, ageFrom = from, ageTo = to, ageUnit = unit, minValue = min, maxValue = max, criticalLow = low, criticalHigh = high };

    // Pehli baar category bhi banata hai
    private static async Task<(Guid Test, Guid Parameter)> AddParameterAsync(HttpClient client, string testCode, string name)
    {
        var categories = await ListAsync(client, "/api/tests/categories");
        var categoryId = categories.Count > 0
            ? categories[0].GetProperty("id").GetGuid()
            : await AddAsync(client, "/api/tests/categories", new { code = "GEN", name = "General" });
        var testId = await AddAsync(client, Tests, new { code = testCode, name = testCode, categoryId, sampleType = "Whole Blood", price = 100 });
        return (testId, await AddAsync(client, Parameters, new { testId, name, unit = "g/dL" }));
    }

    private static async Task<Guid> AddAsync(HttpClient client, string url, object body)
    {
        var (status, root) = await SendAsync(client, HttpMethod.Post, url, body);
        Assert.Equal(HttpStatusCode.Created, status);
        return root.GetProperty("response").GetProperty("id").GetGuid();
    }

    private static async Task<int> CountAsync(HttpClient client, Guid parameterId) =>
        (await ListAsync(client, Parameters)).Single(x => x.GetProperty("id").GetGuid() == parameterId).GetProperty("rangeCount").GetInt32();

    private static async Task<List<JsonElement>> ListAsync(HttpClient client, string url)
    {
        var (status, root) = await SendAsync(client, HttpMethod.Post, $"{url}/search", new { take = 100 });
        Assert.Equal(HttpStatusCode.OK, status);
        // Ranges apne parameter ke andar aati hain
        var rows = root.GetProperty("response").GetProperty("data").EnumerateArray();
        return url == Url ? [.. rows.SelectMany(x => x.GetProperty("ranges").EnumerateArray())] : [.. rows];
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
