using Lab.Api.Tests.Support;
using Lab.Domain.Constants;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Lab.Api.Tests.Flow;

// Login kiya hua ek user; booking se report tak ke test isi se chalte hain
internal sealed class LabDriver(ApiFactory factory, HttpClient client, Guid companyId)
{
    public static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(5.5));

    // sameLabAs: usi lab ka doosra user
    public static async Task<LabDriver> LoginAsync(ApiFactory factory, int n, string role = Roles.Owner, LabDriver? sameLabAs = null)
    {
        var user = await UserSeeder.SeedAsync(factory, n, u =>
        {
            u.Role = role;
            u.FullName = $"{role} {n}";
            if (sameLabAs is not null) u.CompanyId = sameLabAs.CompanyId;
        });
        var client = factory.CreateApiClient();
        var res = await client.PostAsJsonAsync("/api/auth/login",
            new { userId = user.Email, password = UserSeeder.Password, rememberMe = false, captchaId = Guid.NewGuid(), captchaAnswer = "ABCDEF" });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        return new(factory, client, user.CompanyId!.Value);
    }

    public Guid CompanyId => companyId;
    public ApiFactory Factory => factory;

    public async Task<(HttpStatusCode Status, JsonElement Root)> SendAsync(HttpMethod method, string url, object? body = null)
    {
        var req = new HttpRequestMessage(method, $"/api/{url}");
        if (body is not null) req.Content = JsonContent.Create(body);
        var res = await client.SendAsync(req);
        var text = await res.Content.ReadAsStringAsync();
        return (res.StatusCode, text.Length == 0 ? default : JsonDocument.Parse(text).RootElement.Clone());
    }

    public async Task<JsonElement> OkAsync(HttpMethod method, string url, object? body = null)
    {
        var (status, root) = await SendAsync(method, url, body);
        Assert.True(status is HttpStatusCode.OK or HttpStatusCode.Created, $"{method} {url}: {(int)status} {root}");
        return root.GetProperty("response");
    }

    public async Task<string> FailAsync(HttpStatusCode expected, HttpMethod method, string url, object? body = null)
    {
        var (status, root) = await SendAsync(method, url, body);
        Assert.True(status == expected, $"{method} {url}: {(int)status} {root}");
        return root.ValueKind == JsonValueKind.Object ? root.GetProperty("error").GetString()! : "";
    }

    public Task<JsonElement> GetAsync(string url) => OkAsync(HttpMethod.Get, url);
    public Task<JsonElement> PostAsync(string url, object? body = null) => OkAsync(HttpMethod.Post, url, body);
    public Task<JsonElement> PutAsync(string url, object body) => OkAsync(HttpMethod.Put, url, body);

    public async Task<List<JsonElement>> SearchAsync(string url, object body) =>
        [.. (await PostAsync(url, body)).GetProperty("data").EnumerateArray()];

    public async Task<Guid> CategoryAsync(string code = "HEM") =>
        (await PostAsync("tests/categories", new { code, name = $"{code} category" })).Id();

    public async Task<Guid> TestAsync(Guid categoryId, string code, decimal price, string sampleType = "Whole Blood", string? container = "EDTA") =>
        (await PostAsync("tests", new { code, name = $"{code} test", categoryId, sampleType, container, price, turnaroundHours = 6 })).Id();

    public async Task<Guid> ParameterAsync(Guid testId, string name, decimal? low = null, decimal? high = null) =>
        (await PostAsync("tests/parameters", new { testId, name, unit = "g/dL", criticalLow = low, criticalHigh = high })).Id();

    public async Task<Guid> PatientAsync(string name = "Asha", string mobile = "9811100011", string gender = "Female", string? email = null) =>
        (await PostAsync("patients", new
        {
            firstName = name, lastName = "Verma", dateOfBirth = Today.AddYears(-30), gender, mobileNo = mobile, email
        })).Id();

    public async Task<Guid> DoctorAsync(string name = "Meera Rao") =>
        (await PostAsync("doctors", new { name, specialization = "Physician", mobileNo = "9822200022" })).Id();

    public static object Booking(Guid patientId, Guid[] testIds, Guid[]? packageIds = null, decimal discount = 0, decimal paid = 0,
        Guid? doctorId = null, DateOnly? date = null) => new
    {
        patientId, doctorId, bookingDate = date ?? Today, isHomeCollection = false, testIds, packageIds = packageIds ?? [], discount,
        paidNow = paid, paymentMethod = paid > 0 ? "Cash" : null
    };

    public Task<JsonElement> BookAsync(Guid patientId, params Guid[] testIds) => PostAsync("bookings", Booking(patientId, testIds));

    // Saare baaki test ka sample lekar lab mein receive karta hai; sample ids lautata hai
    public async Task<List<Guid>> CollectAndReceiveAsync(JsonElement booking)
    {
        var samples = await PostAsync("samples", Collect(booking));
        var ids = samples.EnumerateArray().Select(x => x.Id()).ToList();
        foreach (var id in ids) await PostAsync($"samples/{id}/receive");
        return ids;
    }

    public static object Collect(JsonElement booking) => new
    {
        bookingId = booking.Id(),
        orderIds = booking.GetProperty("tests").EnumerateArray().Where(x => x.GetProperty("sampleType").GetString() != "No Sample").Select(x => x.Id()),
        collectedOn = DateTime.UtcNow.AddMinutes(-90), collectedBy = "Ravi"
    };

    public Task<JsonElement> ResultsAsync(Guid orderId, bool submit, params (Guid? Parameter, string Value)[] results) =>
        PutAsync($"laboratory/{orderId}/results", new { submit, results = results.Select(x => new { parameterId = x.Parameter, value = x.Value }) });

    public Task<JsonElement> ReviewAsync(Guid orderId, string action, string? remarks = null, bool newSample = false) =>
        PostAsync($"laboratory/{orderId}/review", new { action, remarks, newSample });
}

internal static class JsonExtensions
{
    public static Guid Id(this JsonElement x) => x.GetProperty("id").GetGuid();
    public static string? Text(this JsonElement x, string name) => x.GetProperty(name).GetString();
    public static decimal Number(this JsonElement x, string name) => x.GetProperty(name).GetDecimal();
}
