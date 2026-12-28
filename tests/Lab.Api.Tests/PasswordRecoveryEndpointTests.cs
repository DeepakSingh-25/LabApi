using Lab.Api.Tests.Support;
using Lab.Application.Interfaces.IService;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Lab.Api.Tests;

[Collection(EndpointCollection.Name)]
public class PasswordRecoveryEndpointTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory factory;
    public PasswordRecoveryEndpointTests(ApiFactory factory) => this.factory = factory;

    [Fact]
    public async Task Forgot_UnknownAndKnownEmail_ReturnsSameAcknowledgment()
    {
        var user = await UserSeeder.SeedAsync(factory, 800);
        var client = factory.CreateApiClient();
        var unknown = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = "missing800@example.com", captchaId = Guid.NewGuid(), captchaAnswer = "ABCDEF" });
        var known = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = user.Email, captchaId = Guid.NewGuid(), captchaAnswer = "ABCDEF" });

        Assert.Equal(HttpStatusCode.OK, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.OK, known.StatusCode);
        var unknownBody = JsonDocument.Parse(await unknown.Content.ReadAsStringAsync()).RootElement;
        var knownBody = JsonDocument.Parse(await known.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(unknownBody.GetProperty("response").GetString(), knownBody.GetProperty("response").GetString());
        Assert.Equal(200, knownBody.GetProperty("code").GetInt32());
        Assert.Equal(JsonValueKind.Null, knownBody.GetProperty("error").ValueKind);
    }

    [Fact]
    public async Task Reset_ValidCode_ChangesPasswordAndConsumesCode()
    {
        var user = await UserSeeder.SeedAsync(factory, 801);
        var client = factory.CreateApiClient();
        await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = user.Email, captchaId = Guid.NewGuid(), captchaAnswer = "ABCDEF" });
        var sent = Assert.Single(factory.Email.Sent, x => x.To == user.Email);
        var code = Regex.Match(sent.Body, @"code is (\d{6})").Groups[1].Value;
        Assert.Matches("^[0-9]{6}$", code);

        var response = await client.PostAsJsonAsync("/api/auth/reset-password", new { email = user.Email, otpValue = code, newPassword = "Changed@1234" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var scope = factory.Services.CreateScope();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        using var db = factory.OpenDb();
        var saved = await db.Users.SingleAsync(x => x.Id == user.Id);
        Assert.True(hasher.Verify("Changed@1234", saved.PasswordHash));
        Assert.NotNull((await db.OtpCodes.SingleAsync(x => x.UserId == user.Id)).ConsumedOn);

        var reuse = await client.PostAsJsonAsync("/api/auth/reset-password", new { email = user.Email, otpValue = code, newPassword = "Another@1234" });
        Assert.Equal(HttpStatusCode.BadRequest, reuse.StatusCode);
    }

    [Fact]
    public async Task UnverifiedAccount_CanRecoverPasswordAndVerifyEmailWithResetCode()
    {
        var user = await UserSeeder.SeedAsync(factory, 802, u => u.EmailVerified = false);
        using var client = factory.CreateApiClient();
        var forgot = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = user.Email, captchaId = Guid.NewGuid(), captchaAnswer = "ABCDEF" });
        Assert.Equal(HttpStatusCode.OK, forgot.StatusCode);
        var sent = Assert.Single(factory.Email.Sent, x => x.To == user.Email);
        var code = Regex.Match(sent.Body, @"code is (\d{6})").Groups[1].Value;
        Assert.Matches("^[0-9]{6}$", code);

        var reset = await client.PostAsJsonAsync("/api/auth/reset-password", new { email = user.Email, otpValue = code, newPassword = "Recovered@1234" });
        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);

        using var scope = factory.Services.CreateScope();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        using var db = factory.OpenDb();
        var saved = await db.Users.SingleAsync(x => x.Id == user.Id);
        Assert.True(saved.EmailVerified);
        Assert.True(hasher.Verify("Recovered@1234", saved.PasswordHash));

        var login = await client.PostAsJsonAsync("/api/auth/login", new
        {
            userId = user.Email,
            password = "Recovered@1234",
            rememberMe = false,
            captchaId = Guid.NewGuid(),
            captchaAnswer = "ABCDEF"
        });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        using var body = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        Assert.Equal("Success", body.RootElement.GetProperty("response").GetProperty("status").GetString());
    }
}
