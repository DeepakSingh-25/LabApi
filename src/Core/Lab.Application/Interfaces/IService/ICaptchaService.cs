namespace Lab.Application.Interfaces.IService
{
    // ImageSvg = inline SVG markup (no external image lib); ExpiresOn UTC
    public record CaptchaChallenge(Guid CaptchaId, string ImageSvg, DateTime ExpiresOn);

    public interface ICaptchaService
    {
        // Naya challenge banata hai aur IMemoryCache me daal deta hai
        CaptchaChallenge Generate();

        // Match ho ya na ho, cache se turant hata deta hai — single use, retry kabhi nahi
        bool Validate(Guid? captchaId, string? answer);
    }
}
