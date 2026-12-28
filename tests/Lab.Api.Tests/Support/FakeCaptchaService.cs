using Lab.Application.Interfaces.IService;

namespace Lab.Api.Tests.Support;

// Deterministic test double — captcha khud yahan test nahi hoti (CaptchaTests.cs real service test karta hai)
internal sealed class FakeCaptchaService : ICaptchaService
{
    private static readonly Guid FixedId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public CaptchaChallenge Generate() =>
        new(FixedId, "<svg xmlns=\"http://www.w3.org/2000/svg\"></svg>", DateTime.UtcNow.AddYears(1));

    public bool Validate(Guid? captchaId, string? answer) => true;
}
