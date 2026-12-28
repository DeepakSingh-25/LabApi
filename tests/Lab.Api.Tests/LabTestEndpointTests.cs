using Lab.Api.Tests.Support;
using Lab.Domain.Constants;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Lab.Api.Tests;

[Collection(EndpointCollection.Name)]
public class LabTestEndpointTests
{
    private const string Url = "/api/tests";
    private const string Categories = "/api/tests/categories";

    [Fact]
    public async Task AddEditDelete_FullCycle_AndCategoryCount()
    {
        using var factory = new ApiFactory();
        var owner = await ClientAsync(factory, 501);
        var hem = await AddCategoryAsync(owner, "HEM", "Hematology");
        var bio = await AddCategoryAsync(owner, "BIO", "Biochemistry");

        var (addStatus, added) = await SendAsync(owner, HttpMethod.Post, Url, new
        {
            code = " cbc ", name = " Complete Blood Count ", categoryId = hem, sampleType = "Whole Blood",
            container = "EDTA tube", price = 350.50m, turnaroundHours = 6, preparation = " "
        });
        Assert.Equal(HttpStatusCode.Created, addStatus);
        var row = added.GetProperty("response");
        Assert.Equal("CBC", row.GetProperty("code").GetString());
        Assert.Equal("Hematology", row.GetProperty("categoryName").GetString());
        Assert.Equal(350.50m, row.GetProperty("price").GetDecimal());
        Assert.Equal(JsonValueKind.Null, row.GetProperty("preparation").ValueKind);
        Assert.True(row.GetProperty("isActive").GetBoolean());
        var url = $"{Url}/{row.GetProperty("id").GetGuid()}";
        Assert.Equal(1, await CountAsync(owner, hem));

        // Doosri category mein le jao
        var (editStatus, _) = await SendAsync(owner, HttpMethod.Put, url, Body(bio, "CBC", "Complete Blood Count", price: 0));
        Assert.Equal(HttpStatusCode.OK, editStatus);
        var only = Assert.Single(await ListAsync(owner, Url));
        Assert.Equal("Biochemistry", only.GetProperty("categoryName").GetString());
        Assert.Equal(0, only.GetProperty("price").GetDecimal());
        Assert.Equal(0, await CountAsync(owner, hem));

        Assert.Equal(HttpStatusCode.OK, (await SendAsync(owner, HttpMethod.Delete, url)).Status);
        Assert.Empty(await ListAsync(owner, Url));
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(owner, HttpMethod.Put, url, Body(bio))).Status);
    }

    [Fact]
    public async Task Category_WithTests_CannotBeDeleted()
    {
        using var factory = new ApiFactory();
        var owner = await ClientAsync(factory, 502);
        var hem = await AddCategoryAsync(owner, "HEM", "Hematology");
        var (_, added) = await SendAsync(owner, HttpMethod.Post, Url, Body(hem));

        var (blocked, root) = await SendAsync(owner, HttpMethod.Delete, $"{Categories}/{hem}");
        Assert.Equal(HttpStatusCode.Conflict, blocked);
        Assert.Equal("This category still has 1 test. Move or delete them first.", root.GetProperty("error").GetString());

        await SendAsync(owner, HttpMethod.Delete, $"{Url}/{added.GetProperty("response").GetProperty("id").GetGuid()}");
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(owner, HttpMethod.Delete, $"{Categories}/{hem}")).Status);
    }

    [Fact]
    public async Task InactiveCategory_OnlyKeepsTheTestsItHas()
    {
        using var factory = new ApiFactory();
        var owner = await ClientAsync(factory, 503);
        var hem = await AddCategoryAsync(owner, "HEM", "Hematology");
        var (_, added) = await SendAsync(owner, HttpMethod.Post, Url, Body(hem));
        await SendAsync(owner, HttpMethod.Put, $"{Categories}/{hem}", new { code = "HEM", name = "Hematology", isActive = false });

        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(owner, HttpMethod.Post, Url, Body(hem, "ESR", "ESR"))).Status);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(owner, HttpMethod.Put,
            $"{Url}/{added.GetProperty("response").GetProperty("id").GetGuid()}", Body(hem, "CBC", "CBC new name"))).Status);
    }

    [Fact]
    public async Task OtherLab_CannotSeeChangeOrUseMyCategory()
    {
        using var factory = new ApiFactory();
        var labA = await ClientAsync(factory, 504);
        var labB = await ClientAsync(factory, 505);
        var hemA = await AddCategoryAsync(labA, "HEM", "Hematology");
        var hemB = await AddCategoryAsync(labB, "HEM", "Hematology");
        var (_, added) = await SendAsync(labA, HttpMethod.Post, Url, Body(hemA));
        var url = $"{Url}/{added.GetProperty("response").GetProperty("id").GetGuid()}";

        Assert.Empty(await ListAsync(labB, Url));
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(labB, HttpMethod.Put, url, Body(hemB))).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(labB, HttpMethod.Delete, url)).Status);
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(labB, HttpMethod.Post, Url, Body(hemA))).Status);
        Assert.Equal(HttpStatusCode.Created, (await SendAsync(labB, HttpMethod.Post, Url, Body(hemB))).Status);
        Assert.Equal(1, await CountAsync(labA, hemA));
    }

    [Fact]
    public async Task DuplicateAndInvalidInput_AreRefused()
    {
        using var factory = new ApiFactory();
        var owner = await ClientAsync(factory, 506);
        var hem = await AddCategoryAsync(owner, "HEM", "Hematology");
        await SendAsync(owner, HttpMethod.Post, Url, Body(hem));

        async Task Refused(object body, HttpStatusCode status, string error)
        {
            var (actual, root) = await SendAsync(owner, HttpMethod.Post, Url, body);
            Assert.Equal(error, root.GetProperty("error").GetString());
            Assert.Equal(status, actual);
        }

        await Refused(Body(hem, "cbc", "Other"), HttpStatusCode.Conflict, "This test code is already in use.");
        await Refused(Body(hem, "ESR", "CBC"), HttpStatusCode.Conflict, "This test name is already in use.");
        await Refused(Body(null, "ESR", "ESR"), HttpStatusCode.BadRequest, "Select a category");
        await Refused(Body(hem, "ESR", "ESR", sampleType: "Juice"), HttpStatusCode.BadRequest, "Select a valid Sample Type");
        await Refused(Body(hem, "ESR", "ESR", price: null), HttpStatusCode.BadRequest, "Price is required");
        await Refused(Body(hem, "ESR", "ESR", price: -1), HttpStatusCode.BadRequest, "Price must be between 0 and 9999999.99");
        await Refused(Body(hem, "ESR", "ESR", price: 1.005m), HttpStatusCode.BadRequest, "Price can have at most 2 decimal places");
        await Refused(Body(hem, "ESR", "ESR", hours: 0), HttpStatusCode.BadRequest, "Turnaround time must be between 1 hour and 90 days");
    }

    [Theory]
    [InlineData(Roles.LabTechnician, HttpStatusCode.OK)]
    [InlineData(Roles.Receptionist, HttpStatusCode.Forbidden)]
    public async Task OtherRoles_NeverChange_AndOnlyLabRolesView(string role, HttpStatusCode view)
    {
        using var factory = new ApiFactory();
        var client = await ClientAsync(factory, 507, role);

        Assert.Equal(view, (await SendAsync(client, HttpMethod.Post, $"{Url}/search", new { })).Status);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(client, HttpMethod.Post, Url, Body(Guid.NewGuid()))).Status);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(client, HttpMethod.Put, $"{Url}/{Guid.NewGuid()}", Body(Guid.NewGuid()))).Status);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(client, HttpMethod.Delete, $"{Url}/{Guid.NewGuid()}")).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(factory.CreateApiClient(), HttpMethod.Post, $"{Url}/search", new { })).Status);
    }

    private static object Body(Guid? categoryId, string code = "CBC", string name = "CBC",
        string sampleType = "Whole Blood", decimal? price = 350, int? hours = null) =>
        new { code, name, categoryId, sampleType, price, turnaroundHours = hours };

    private static async Task<Guid> AddCategoryAsync(HttpClient client, string code, string name)
    {
        var (status, root) = await SendAsync(client, HttpMethod.Post, Categories, new { code, name });
        Assert.Equal(HttpStatusCode.Created, status);
        return root.GetProperty("response").GetProperty("id").GetGuid();
    }

    private static async Task<int> CountAsync(HttpClient client, Guid categoryId) =>
        (await ListAsync(client, Categories)).Single(x => x.GetProperty("id").GetGuid() == categoryId).GetProperty("testCount").GetInt32();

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
