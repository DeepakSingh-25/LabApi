using Lab.Api.Tests.Support;
using Lab.Domain.Constants;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Lab.Api.Tests;

[Collection(EndpointCollection.Name)]
public class DoctorEndpointTests
{
    private const string Url = "/api/doctors";

    [Fact]
    public async Task AddEditDelete_FullCycle()
    {
        using var factory = new ApiFactory();
        var owner = await ClientAsync(factory, 801);

        var (addStatus, added) = await SendAsync(owner, HttpMethod.Post, Url, new
        {
            name = " Dr. Meera Rao ", specialization = " Cardiologist ", hospital = " ", mobileNo = " 9876500001 ", email = " Meera@Clinic.COM "
        });
        Assert.Equal(HttpStatusCode.Created, addStatus);
        var row = added.GetProperty("response");
        Assert.Equal("Meera Rao", row.GetProperty("name").GetString());
        Assert.Equal("Cardiologist", row.GetProperty("specialization").GetString());
        Assert.Equal(JsonValueKind.Null, row.GetProperty("hospital").ValueKind);
        Assert.Equal("9876500001", row.GetProperty("mobileNo").GetString());
        Assert.Equal("meera@clinic.com", row.GetProperty("email").GetString());
        Assert.True(row.GetProperty("isActive").GetBoolean());
        var url = $"{Url}/{row.GetProperty("id").GetGuid()}";

        // Bina kuch badle save bhi chalna chahiye
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(owner, HttpMethod.Put, url, Body("Meera Rao", "9876500001"))).Status);
        await SendAsync(owner, HttpMethod.Post, Url, Body("Anil Shah", "9876500002"));
        Assert.Equal(["Anil Shah", "Meera Rao"], (await ListAsync(owner)).Select(x => x.GetProperty("name").GetString()));

        Assert.Equal(HttpStatusCode.OK, (await SendAsync(owner, HttpMethod.Delete, url)).Status);
        Assert.Single(await ListAsync(owner));
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(owner, HttpMethod.Put, url, Body())).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(owner, HttpMethod.Delete, url)).Status);
    }

    [Theory]
    [InlineData("Dr Meera Rao", "Meera Rao")]
    [InlineData("DR.Meera Rao", "Meera Rao")]
    [InlineData("Dr. Dr. Meera Rao", "Meera Rao")]
    [InlineData("Drishti Rao", "Drishti Rao")]
    public async Task Title_IsNotPartOfTheName(string typed, string saved)
    {
        using var factory = new ApiFactory();
        var owner = await ClientAsync(factory, 802);
        var (_, root) = await SendAsync(owner, HttpMethod.Post, Url, Body(typed));
        Assert.Equal(saved, root.GetProperty("response").GetProperty("name").GetString());
    }

    [Fact]
    public async Task SameDoctorTwice_IsRefused_ButClinicMayShareAMobile()
    {
        using var factory = new ApiFactory();
        var owner = await ClientAsync(factory, 803);
        await SendAsync(owner, HttpMethod.Post, Url, Body());

        var (status, root) = await SendAsync(owner, HttpMethod.Post, Url, Body("Dr. Meera Rao"));
        Assert.Equal(HttpStatusCode.Conflict, status);
        Assert.Equal("This doctor is already in your list with the same mobile number.", root.GetProperty("error").GetString());

        Assert.Equal(HttpStatusCode.Created, (await SendAsync(owner, HttpMethod.Post, Url, Body("Suresh Rao"))).Status);
        Assert.Equal(HttpStatusCode.Created, (await SendAsync(owner, HttpMethod.Post, Url, Body(mobile: "9876500009"))).Status);
    }

    [Fact]
    public async Task InvalidInput_IsRefused()
    {
        using var factory = new ApiFactory();
        var owner = await ClientAsync(factory, 804);

        async Task Refused(object body, string error)
        {
            var (status, root) = await SendAsync(owner, HttpMethod.Post, Url, body);
            Assert.Equal(error, root.GetProperty("error").GetString());
            Assert.Equal(HttpStatusCode.BadRequest, status);
        }

        await Refused(Body(" Dr. "), "Doctor Name is required");
        await Refused(Body(specialization: " "), "Specialization is required");
        await Refused(Body(mobile: "12345"), "Enter a valid 10 digit mobile number");
        await Refused(Body(mobile: "5876500001"), "Enter a valid 10 digit mobile number");
        await Refused(Body(email: "not an email"), "Enter a valid Email");
        await Refused(Body(email: "a@b.com,c@d.com"), "Enter a valid Email");
        Assert.Empty(await ListAsync(owner));
    }

    [Fact]
    public async Task OtherLab_CannotSeeOrChange()
    {
        using var factory = new ApiFactory();
        var labA = await ClientAsync(factory, 805);
        var labB = await ClientAsync(factory, 806);
        var (_, added) = await SendAsync(labA, HttpMethod.Post, Url, Body());
        var url = $"{Url}/{added.GetProperty("response").GetProperty("id").GetGuid()}";

        Assert.Empty(await ListAsync(labB));
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(labB, HttpMethod.Put, url, Body())).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(labB, HttpMethod.Delete, url)).Status);
        // Wahi doctor doosri lab ki list mein bhi ho sakta hai
        Assert.Equal(HttpStatusCode.Created, (await SendAsync(labB, HttpMethod.Post, Url, Body())).Status);
        Assert.Single(await ListAsync(labA));
    }

    [Theory]
    [InlineData(Roles.Receptionist, HttpStatusCode.OK, HttpStatusCode.Created)]
    [InlineData(Roles.Pathologist, HttpStatusCode.OK, HttpStatusCode.Forbidden)]
    [InlineData(Roles.LabTechnician, HttpStatusCode.Forbidden, HttpStatusCode.Forbidden)]
    public async Task Roles_ViewAndAdd_ButOnlyOwnerDeletes(string role, HttpStatusCode view, HttpStatusCode add)
    {
        using var factory = new ApiFactory();
        var client = await ClientAsync(factory, 807, role);

        Assert.Equal(view, (await SendAsync(client, HttpMethod.Post, $"{Url}/search", new { })).Status);
        Assert.Equal(add, (await SendAsync(client, HttpMethod.Post, Url, Body())).Status);
        Assert.Equal(add == HttpStatusCode.Created ? HttpStatusCode.NotFound : HttpStatusCode.Forbidden,
            (await SendAsync(client, HttpMethod.Put, $"{Url}/{Guid.NewGuid()}", Body())).Status);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(client, HttpMethod.Delete, $"{Url}/{Guid.NewGuid()}")).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(factory.CreateApiClient(), HttpMethod.Post, $"{Url}/search", new { })).Status);
    }

    private static object Body(string name = "Meera Rao", string mobile = "9876500001",
        string specialization = "Cardiologist", string? email = null) =>
        new { name, specialization, hospital = "City Hospital", mobileNo = mobile, email };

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
