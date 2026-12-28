using Lab.Api.Tests.Support;
using Lab.Domain.Configurations;
using Lab.Persistence.Service;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Lab.Api.Tests;

// CaptchaService ko seedha (unit) + GET /api/auth/captcha ko HTTP se (real service, fake nahi) test karta hai
[Collection(EndpointCollection.Name)]
public class CaptchaTests
{
    private static string CacheKey(Guid id) => "captcha:" + id;

    private static CaptchaService MakeService(IMemoryCache cache, FakeTimeProvider clock, AuthConfig? config = null) =>
        new(cache, Options.Create(config ?? new AuthConfig()), clock);

    // ---- CaptchaService unit tests ----

    [Fact]
    public void Generate_ReturnsSvgAndStoresAnswerInCache()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var service = MakeService(cache, clock);

        var challenge = service.Generate();

        Assert.NotEqual(Guid.Empty, challenge.CaptchaId);
        Assert.Contains("<svg", challenge.ImageSvg);
        Assert.True(cache.TryGetValue(CacheKey(challenge.CaptchaId), out string? answer));
        Assert.NotNull(answer);
        Assert.Equal(6, answer!.Length); // default AuthConfig.CaptchaLength
        Assert.Equal(clock.GetUtcNow().UtcDateTime.AddMinutes(new AuthConfig().CaptchaExpiryMinutes), challenge.ExpiresOn);
    }

    [Fact]
    public void Validate_CorrectAnswer_SucceedsOnceThenFailsOnReuse()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        var service = MakeService(cache, clock);
        var challenge = service.Generate();
        cache.TryGetValue(CacheKey(challenge.CaptchaId), out string? answer);

        var first = service.Validate(challenge.CaptchaId, answer);
        var second = service.Validate(challenge.CaptchaId, answer);

        Assert.True(first);
        Assert.False(second); // single use — consumed on first validate
    }

    [Fact]
    public void Validate_AnswerIsCaseInsensitiveAndTrimmed()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        var service = MakeService(cache, clock);
        var challenge = service.Generate();
        cache.TryGetValue(CacheKey(challenge.CaptchaId), out string? answer);

        var result = service.Validate(challenge.CaptchaId, "  " + answer!.ToLowerInvariant() + "  ");

        Assert.True(result);
    }

    [Fact]
    public void Validate_WrongAnswer_FailsAndConsumesChallenge()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        var service = MakeService(cache, clock);
        var challenge = service.Generate();
        cache.TryGetValue(CacheKey(challenge.CaptchaId), out string? answer);
        var wrong = (answer == "ZZZZZZ" ? "YYYYYY" : "ZZZZZZ")[..answer!.Length];

        var first = service.Validate(challenge.CaptchaId, wrong);
        var second = service.Validate(challenge.CaptchaId, answer); // consumed already, even with right answer

        Assert.False(first);
        Assert.False(second);
    }

    [Fact]
    public void Validate_UnknownOrEmptyCaptchaId_Fails()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        var service = MakeService(cache, clock);

        Assert.False(service.Validate(Guid.NewGuid(), "ABCDEF"));
        Assert.False(service.Validate(null, "ABCDEF"));
        Assert.False(service.Validate(Guid.Empty, "ABCDEF"));
    }

    // MemoryCache apna internal clock use karta hai (FakeTimeProvider nahi) — isliye real expiry ki jagah
    // seedha cache se entry hata ke wahi scenario simulate karte hain jo AbsoluteExpiration guzarne par hota
    [Fact]
    public void Validate_ChallengeExpiredAndRemovedFromCache_Fails()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        var service = MakeService(cache, clock, new AuthConfig { CaptchaExpiryMinutes = 5 });
        var challenge = service.Generate();
        cache.TryGetValue(CacheKey(challenge.CaptchaId), out string? answer);

        cache.Remove(CacheKey(challenge.CaptchaId));

        Assert.False(service.Validate(challenge.CaptchaId, answer));
    }

    // ---- HTTP endpoint (real ICaptchaService — ApiFactory ka fake override nahi) ----

    [Fact]
    public async Task GetCaptcha_Returns200WithCaptchaIdAndSvg()
    {
        using var factory = new ApiFactory(useRealCaptcha: true);
        var client = factory.CreateApiClient();

        var res = await client.GetAsync("/api/auth/captcha");

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var root = JsonDocument.Parse(await res.Content.ReadAsStringAsync()).RootElement;
        var data = root.GetProperty("response");
        Assert.True(Guid.TryParse(data.GetProperty("captchaId").GetString(), out var id));
        Assert.NotEqual(Guid.Empty, id);
        Assert.Contains("<svg", data.GetProperty("imageSvg").GetString());
        Assert.True(data.TryGetProperty("expiresOn", out _));
    }

    [Fact]
    public async Task GetCaptcha_TwoCalls_ReturnDifferentCaptchaIds()
    {
        using var factory = new ApiFactory(useRealCaptcha: true);
        var client = factory.CreateApiClient();

        var first = await client.GetFromJsonAsync<JsonElement>("/api/auth/captcha");
        var second = await client.GetFromJsonAsync<JsonElement>("/api/auth/captcha");

        Assert.NotEqual(
            first.GetProperty("response").GetProperty("captchaId").GetString(),
            second.GetProperty("response").GetProperty("captchaId").GetString());
    }
}
