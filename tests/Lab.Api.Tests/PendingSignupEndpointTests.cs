using Lab.Api.Tests.Support;
using Lab.Domain.Constants;
using Lab.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Lab.Api.Tests;

// User aur company sahi OTP ke baad hi bante hain. Har test apna ApiFactory leta hai (auth limiter 10/min)
[Collection(EndpointCollection.Name)]
public class PendingSignupEndpointTests
{
    private static async Task<(HttpStatusCode Status, JsonElement Root)> Post(ApiFactory factory, string action, object body)
    {
        var res = await factory.CreateApiClient().PostAsJsonAsync("/api/auth/" + action, body);
        return (res.StatusCode, JsonDocument.Parse(await res.Content.ReadAsStringAsync()).RootElement.Clone());
    }

    private static object Form(string email, string mobile, string labin) => new
    {
        companyName = "Demo Traders Pvt Ltd", labin, registrationType = "Regular", state = "Rajasthan",
        firstName = "Deepak", lastName = "Singh", mobileNo = mobile, email, password = UserSeeder.Password
    };

    private static async Task<Guid> RegisterAsync(ApiFactory factory, string email, string mobile, string labin)
    {
        var (status, root) = await Post(factory, "register", Form(email, mobile, labin));
        Assert.Equal(HttpStatusCode.Created, status);
        return root.GetProperty("response").GetProperty("otpId").GetGuid();
    }

    private static string LastCode(ApiFactory factory, string to) =>
        Regex.Match(factory.Email.Sent.Last(s => s.To == to).Body, @"Your code is (\d{6})\.").Groups[1].Value;

    private static Task<(HttpStatusCode Status, JsonElement Root)> Verify(ApiFactory factory, Guid otpId, string code) =>
        Post(factory, "verify-otp", new { otpId, otpValue = code, rememberMe = false });

    private static Task<(HttpStatusCode Status, JsonElement Root)> Login(ApiFactory factory, string userId, string password = UserSeeder.Password) =>
        Post(factory, "login", new { userId, password, rememberMe = false, captchaId = Guid.NewGuid(), captchaAnswer = "ABCDEF" });

    private static string? Status(JsonElement root) => root.GetProperty("response").GetProperty("status").GetString();

    // Cooldown / expiry ke liye row ko purana dikhao
    private static async Task AgeAsync(ApiFactory factory, Guid id, int minutes)
    {
        using var db = factory.OpenDb();
        await db.PendingSignups.Where(x => x.Id == id).ExecuteUpdateAsync(s => s
            .SetProperty(x => x.CreatedOn, DateTime.UtcNow.AddMinutes(-minutes))
            .SetProperty(x => x.ExpiresOn, DateTime.UtcNow.AddMinutes(10 - minutes)));
    }

    [Fact]
    public async Task CorrectCode_CreatesVerifiedOwnerWithCompany_AndForgetsPendingPassword()
    {
        using var factory = new ApiFactory();
        var (email, mobile, labin) = RegisterData.Unique(301);
        var otpId = await RegisterAsync(factory, email, mobile, labin);

        var (status, root) = await Verify(factory, otpId, LastCode(factory, email));

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("Success", Status(root));
        Assert.False(root.GetProperty("response").TryGetProperty("user", out _));
        using var db = factory.OpenDb();
        var user = await db.Users.AsNoTracking().Include(x => x.Company).SingleAsync(x => x.Email == email);
        Assert.True(user.EmailVerified);
        Assert.Equal(Roles.Owner, user.Role);
        Assert.Equal(mobile, user.MobileNo);
        Assert.Null(user.LastLoginOn);
        Assert.False(await db.RefreshTokens.AnyAsync());
        Assert.Equal((labin, labin.Substring(2, 10), "08", "Rajasthan"),
            (user.Company!.Labin, user.Company.Pan, user.Company.StateCode, user.Company.State));
        var signup = await db.PendingSignups.AsNoTracking().SingleAsync(x => x.Id == otpId);
        Assert.NotNull(signup.ConsumedOn);
        Assert.Equal("", signup.PasswordHash);
        Assert.Equal("Success", Status((await Login(factory, email)).Root));
        // Wahi code dobara nahi chalta
        Assert.Equal("Expired", Status((await Verify(factory, otpId, LastCode(factory, email))).Root));
    }

    [Fact]
    public async Task WrongCode_CreatesNothing_AndFiveWrongCodesCloseIt()
    {
        using var factory = new ApiFactory();
        var (email, mobile, labin) = RegisterData.Unique(302);
        var otpId = await RegisterAsync(factory, email, mobile, labin);
        var code = LastCode(factory, email);
        var wrong = code == "123456" ? "654321" : "123456";

        for (var left = 4; left >= 0; left--)
            Assert.Equal(left, (await Verify(factory, otpId, wrong)).Root.GetProperty("response").GetProperty("attemptsLeft").GetInt32());

        Assert.Equal("Expired", Status((await Verify(factory, otpId, code)).Root));
        using var db = factory.OpenDb();
        Assert.False(await db.Users.AnyAsync());
        Assert.False(await db.Companies.AnyAsync());
    }

    [Fact]
    public async Task UnfinishedSignup_DoesNotHoldMobileOrGstin()
    {
        using var factory = new ApiFactory();
        var (email, mobile, labin) = RegisterData.Unique(303);
        var typo = await RegisterAsync(factory, "typo@x.in", mobile, labin);
        var typoCode = LastCode(factory, "typo@x.in");

        var otpId = await RegisterAsync(factory, email, mobile, labin);
        Assert.Equal("Success", Status((await Verify(factory, otpId, LastCode(factory, email))).Root));

        // Pehla wala ab poora nahi ho sakta: mobile aur GSTIN ja chuke
        var (status, root) = await Verify(factory, typo, typoCode);
        Assert.Equal(HttpStatusCode.Conflict, status);
        Assert.Equal("Mobile number is already registered.", root.GetProperty("error").GetString());
        using var db = factory.OpenDb();
        Assert.Equal(1, await db.Companies.CountAsync());
    }

    [Fact]
    public async Task SignupAgainWithSameEmail_WaitsForCooldown_ThenUsesTheNewForm()
    {
        using var factory = new ApiFactory();
        var (email, mobile, labin) = RegisterData.Unique(304);
        var first = await RegisterAsync(factory, email, mobile, labin);
        var firstCode = LastCode(factory, email);
        var corrected = RegisterData.Unique(305);

        Assert.Equal(HttpStatusCode.TooManyRequests, (await Post(factory, "register", Form(email, mobile, corrected.Labin))).Status);
        await AgeAsync(factory, first, 2);
        var second = await RegisterAsync(factory, email, mobile, corrected.Labin);

        Assert.Equal("Expired", Status((await Verify(factory, first, firstCode)).Root));
        Assert.Equal("Success", Status((await Verify(factory, second, LastCode(factory, email))).Root));
        using var db = factory.OpenDb();
        Assert.Equal(corrected.Labin, (await db.Companies.SingleAsync()).Labin);
        Assert.Equal("", (await db.PendingSignups.SingleAsync(x => x.Id == first)).PasswordHash);
    }

    [Fact]
    public async Task Resend_SendsNewCode_KeepsTheForm_AndStopsAfterVerify()
    {
        using var factory = new ApiFactory();
        var (email, mobile, labin) = RegisterData.Unique(306);
        var first = await RegisterAsync(factory, email, mobile, labin);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await Post(factory, "resend-otp", new { otpId = first })).Status);
        await AgeAsync(factory, first, 2);

        var (status, root) = await Post(factory, "resend-otp", new { otpId = first });

        Assert.Equal(HttpStatusCode.OK, status);
        var second = root.GetProperty("response").GetProperty("otpId").GetGuid();
        Assert.NotEqual(first, second);
        Assert.Equal("Success", Status((await Verify(factory, second, LastCode(factory, email))).Root));
        Assert.Equal("Success", Status((await Login(factory, mobile)).Root));
        Assert.Equal(HttpStatusCode.Conflict, (await Post(factory, "resend-otp", new { otpId = second })).Status);
    }

    [Fact]
    public async Task Login_BeforeVerify_AsksForTheCode_ButOnlyWithTheRightPassword()
    {
        using var factory = new ApiFactory();
        var (email, mobile, labin) = RegisterData.Unique(307);
        var otpId = await RegisterAsync(factory, email, mobile, labin);

        Assert.Equal(HttpStatusCode.Unauthorized, (await Login(factory, email, "Wrong@1234")).Status);
        foreach (var userId in new[] { email, mobile })
        {
            var (_, root) = await Login(factory, userId);
            Assert.Equal("OTPRequired", Status(root));
            Assert.Equal(otpId, root.GetProperty("response").GetProperty("otpId").GetGuid());
        }
        Assert.Single(factory.Email.Sent);

        // Code purana ho gaya to login naya bhejta hai
        await AgeAsync(factory, otpId, 20);
        var again = (await Login(factory, email)).Root.GetProperty("response").GetProperty("otpId").GetGuid();
        Assert.NotEqual(otpId, again);
        Assert.Equal("Success", Status((await Verify(factory, again, LastCode(factory, email))).Root));
    }

    [Fact]
    public async Task Database_AllowsOneOpenSignupPerEmail()
    {
        using var factory = new ApiFactory();
        using var db = factory.OpenDb();
        db.PendingSignups.AddRange(new PendingSignup { Email = "same@x.in" }, new PendingSignup { Email = "same@x.in" });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
