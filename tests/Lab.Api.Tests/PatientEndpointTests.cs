using Lab.Api.Tests.Support;
using Lab.Domain.Constants;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Lab.Api.Tests;

[Collection(EndpointCollection.Name)]
public class PatientEndpointTests
{
    private const string Url = "/api/patients";

    [Fact]
    public async Task AddEditDelete_FullCycle_AndNumberIsNeverReused()
    {
        using var factory = new ApiFactory();
        var owner = await ClientAsync(factory, 901);

        var (addStatus, added) = await SendAsync(owner, HttpMethod.Post, Url, new
        {
            firstName = " Meera ", lastName = " ", dateOfBirth = "1990-05-17", gender = "Female", bloodGroup = "O+",
            mobileNo = " 9876500001 ", email = " Meera@Example.COM ", allergies = " Penicillin "
        });
        Assert.Equal(HttpStatusCode.Created, addStatus);
        var row = added.GetProperty("response");
        Assert.Equal("PAT-1001", row.GetProperty("code").GetString());
        Assert.Equal("Meera", row.GetProperty("firstName").GetString());
        Assert.Equal(JsonValueKind.Null, row.GetProperty("lastName").ValueKind);
        Assert.Equal("1990-05-17", row.GetProperty("dateOfBirth").GetString());
        Assert.Equal("meera@example.com", row.GetProperty("email").GetString());
        Assert.Equal("Penicillin", row.GetProperty("allergies").GetString());
        Assert.EndsWith("Z", row.GetProperty("registeredOn").GetString());
        var url = $"{Url}/{row.GetProperty("id").GetGuid()}";

        // Bina naam badle save bhi chalna chahiye, aur number wahi rahe
        var (editStatus, edited) = await SendAsync(owner, HttpMethod.Put, url, Body("Meera", null));
        Assert.Equal(HttpStatusCode.OK, editStatus);
        Assert.Equal("PAT-1001", edited.GetProperty("response").GetProperty("code").GetString());

        Assert.Equal(HttpStatusCode.OK, (await SendAsync(owner, HttpMethod.Delete, url)).Status);
        Assert.Equal((0, ""), await FindAsync(owner));
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(owner, HttpMethod.Put, url, Body())).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(owner, HttpMethod.Delete, url)).Status);

        var (_, next) = await SendAsync(owner, HttpMethod.Post, Url, Body("Meera", null));
        Assert.Equal("PAT-1002", next.GetProperty("response").GetProperty("code").GetString());
    }

    [Fact]
    public async Task Search_ByNameMobileAndCode_NewestFirst_InParts()
    {
        using var factory = new ApiFactory();
        var owner = await ClientAsync(factory, 902);
        await SendAsync(owner, HttpMethod.Post, Url, Body("Meera", "Rao", "9876500001"));
        await SendAsync(owner, HttpMethod.Post, Url, Body("Anil", "Rao", "9876500001"));
        await SendAsync(owner, HttpMethod.Post, Url, Body("Kavita", null, "9123450023", isActive: false));

        Assert.Equal((3, "Kavita,Anil,Meera"), await FindAsync(owner));
        Assert.Equal((2, "Anil,Meera"), await FindAsync(owner, "Rao"));
        Assert.Equal((1, "Meera"), await FindAsync(owner, " Rao  Meera "));
        Assert.Equal((2, "Anil,Meera"), await FindAsync(owner, "+91 98765-00001"));
        Assert.Equal((1, "Kavita"), await FindAsync(owner, "50023"));
        Assert.Equal((1, "Anil"), await FindAsync(owner, "pat-1002"));
        Assert.Equal((1, "Anil"), await FindAsync(owner, "1002"));
        Assert.Equal((0, ""), await FindAsync(owner, "%"));
        Assert.Equal((1, "Kavita"), await FindAsync(owner, isActive: false));
        Assert.Equal((3, "Anil"), await FindAsync(owner, skip: 1, take: 1));
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(owner, HttpMethod.Post, $"{Url}/search", new { take = 1000 })).Status);
    }

    [Fact]
    public async Task SamePersonTwice_IsRefused_ButFamilyMayShareAMobile()
    {
        using var factory = new ApiFactory();
        var owner = await ClientAsync(factory, 903);
        await SendAsync(owner, HttpMethod.Post, Url, Body());

        var (status, root) = await SendAsync(owner, HttpMethod.Post, Url, Body());
        Assert.Equal(HttpStatusCode.Conflict, status);
        Assert.Equal("PAT-1001 already has this name and mobile number.", root.GetProperty("error").GetString());

        Assert.Equal(HttpStatusCode.Created, (await SendAsync(owner, HttpMethod.Post, Url, Body("Anil"))).Status);
        Assert.Equal(HttpStatusCode.Created, (await SendAsync(owner, HttpMethod.Post, Url, Body(mobile: "9876500009"))).Status);
    }

    [Fact]
    public async Task InvalidInput_IsRefused()
    {
        using var factory = new ApiFactory();
        var owner = await ClientAsync(factory, 904);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        async Task Refused(object body, string error)
        {
            var (status, root) = await SendAsync(owner, HttpMethod.Post, Url, body);
            Assert.Equal(error, root.GetProperty("error").GetString());
            Assert.Equal(HttpStatusCode.BadRequest, status);
        }

        await Refused(Body(" "), "First Name is required");
        await Refused(new { firstName = "Meera", gender = "Female", mobileNo = "9876500001" }, "Date of Birth is required");
        await Refused(Body(dob: today.AddDays(5)), "Date of Birth can't be in the future");
        await Refused(Body(dob: today.AddYears(-130)), "Date of Birth can't be more than 120 years ago");
        await Refused(Body(gender: "All"), "Select a valid Gender");
        await Refused(Body(bloodGroup: "C+"), "Select a valid Blood Group");
        await Refused(Body(mobile: "12345"), "Enter a valid 10 digit mobile number");
        await Refused(Body(email: "not an email"), "Enter a valid Email");
        Assert.Equal((0, ""), await FindAsync(owner));
        // Aaj janma bachcha
        Assert.Equal(HttpStatusCode.Created, (await SendAsync(owner, HttpMethod.Post, Url, Body(dob: today))).Status);
    }

    [Fact]
    public async Task OtherLab_CannotSeeOrChange_AndHasItsOwnNumbers()
    {
        using var factory = new ApiFactory();
        var labA = await ClientAsync(factory, 905);
        var labB = await ClientAsync(factory, 906);
        var (_, added) = await SendAsync(labA, HttpMethod.Post, Url, Body());
        var url = $"{Url}/{added.GetProperty("response").GetProperty("id").GetGuid()}";

        Assert.Equal((0, ""), await FindAsync(labB));
        Assert.Equal((0, ""), await FindAsync(labB, "PAT-1001"));
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(labB, HttpMethod.Put, url, Body())).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(labB, HttpMethod.Delete, url)).Status);
        var (_, own) = await SendAsync(labB, HttpMethod.Post, Url, Body());
        Assert.Equal("PAT-1001", own.GetProperty("response").GetProperty("code").GetString());
    }

    [Theory]
    [InlineData(Roles.Receptionist, HttpStatusCode.OK, HttpStatusCode.Created)]
    [InlineData(Roles.Pathologist, HttpStatusCode.OK, HttpStatusCode.Forbidden)]
    [InlineData(Roles.LabTechnician, HttpStatusCode.OK, HttpStatusCode.Forbidden)]
    [InlineData(Roles.Accountant, HttpStatusCode.Forbidden, HttpStatusCode.Forbidden)]
    public async Task Roles_ViewAndAdd_ButOnlyOwnerDeletes(string role, HttpStatusCode view, HttpStatusCode add)
    {
        using var factory = new ApiFactory();
        var client = await ClientAsync(factory, 907, role);

        Assert.Equal(view, (await SendAsync(client, HttpMethod.Post, $"{Url}/search", new { })).Status);
        Assert.Equal(add, (await SendAsync(client, HttpMethod.Post, Url, Body())).Status);
        Assert.Equal(add == HttpStatusCode.Created ? HttpStatusCode.NotFound : HttpStatusCode.Forbidden,
            (await SendAsync(client, HttpMethod.Put, $"{Url}/{Guid.NewGuid()}", Body())).Status);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(client, HttpMethod.Delete, $"{Url}/{Guid.NewGuid()}")).Status);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await SendAsync(factory.CreateApiClient(), HttpMethod.Post, $"{Url}/search", new { })).Status);
    }

    private static object Body(string firstName = "Meera", string? lastName = "Rao", string mobile = "9876500001", DateOnly? dob = null,
        string gender = "Female", string? bloodGroup = null, string? email = null, bool isActive = true) =>
        new { firstName, lastName, dateOfBirth = dob ?? new DateOnly(1990, 5, 17), gender, bloodGroup, mobileNo = mobile, email, isActive };

    private static async Task<(int Total, string Names)> FindAsync(
        HttpClient client, string? text = null, bool? isActive = null, int skip = 0, int take = 30)
    {
        var (status, root) = await SendAsync(client, HttpMethod.Post, $"{Url}/search", new { text, isActive, skip, take });
        Assert.Equal(HttpStatusCode.OK, status);
        var page = root.GetProperty("response");
        return (page.GetProperty("totalCount").GetInt32(),
            string.Join(',', page.GetProperty("data").EnumerateArray().Select(x => x.GetProperty("firstName").GetString())));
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
