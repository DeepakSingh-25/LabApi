using Lab.Application.Interfaces.IService;
using Lab.Domain.Configurations;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Text;

namespace Lab.Persistence.Service
{
    // In-memory, single-use captcha. Koi DB / entity nahi — IMemoryCache hi store hai.
    public class CaptchaService(IMemoryCache cache, IOptions<AuthConfig> options, TimeProvider clock) : ICaptchaService
    {
        // O/0, I/1 jaise ambiguous characters nahi
        private const string Charset = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        private const string Ink = "#17365c";
        private const string Primary = "#1264c8";
        private const string Accent = "#0d9488";

        private static string CacheKey(Guid id) => "captcha:" + id;

        public CaptchaChallenge Generate()
        {
            var config = options.Value;
            var id = Guid.NewGuid();
            var text = RandomText(config.CaptchaLength);
            var expiresOn = clock.GetUtcNow().UtcDateTime.AddMinutes(config.CaptchaExpiryMinutes);

            cache.Set(CacheKey(id), text, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(config.CaptchaExpiryMinutes)
            });

            return new CaptchaChallenge(id, BuildSvg(text), expiresOn);
        }

        public bool Validate(Guid? captchaId, string? answer)
        {
            if (captchaId is not { } id || id == Guid.Empty)
                return false;

            var key = CacheKey(id);
            if (!cache.TryGetValue(key, out string? expected))
                return false;

            // Single use — match ho ya na ho, dobara kaam nahi aayega
            cache.Remove(key);

            return string.Equals((answer ?? "").Trim().ToUpperInvariant(), expected, StringComparison.Ordinal);
        }

        private static string RandomText(int length)
        {
            var builder = new StringBuilder(length);
            for (var i = 0; i < length; i++)
                builder.Append(Charset[RandomNumberGenerator.GetInt32(Charset.Length)]);
            return builder.ToString();
        }

        // Simple branded inline SVG — har character thoda rotate / vertically shift, + noise lines
        private static string BuildSvg(string text)
        {
            const int width = 150;
            const int height = 50;
            var svg = new StringBuilder();
            svg.Append($"""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {width} {height}" width="{width}" height="{height}">""");
            svg.Append($"""<rect width="{width}" height="{height}" fill="#ffffff" />""");

            // Noise lines
            var lineColors = new[] { Ink, Primary, Accent };
            for (var i = 0; i < 3; i++)
            {
                var x1 = RandomNumberGenerator.GetInt32(width);
                var y1 = RandomNumberGenerator.GetInt32(height);
                var x2 = RandomNumberGenerator.GetInt32(width);
                var y2 = RandomNumberGenerator.GetInt32(height);
                svg.Append($"""<line x1="{x1}" y1="{y1}" x2="{x2}" y2="{y2}" stroke="{lineColors[i % lineColors.Length]}" stroke-width="1" opacity="0.35" />""");
            }

            var glyphColors = new[] { Ink, Primary, Accent };
            var step = width / (text.Length + 1);
            for (var i = 0; i < text.Length; i++)
            {
                var x = step * (i + 1);
                var y = height / 2 + RandomNumberGenerator.GetInt32(-6, 7);
                var rotate = RandomNumberGenerator.GetInt32(-20, 21);
                var color = glyphColors[i % glyphColors.Length];
                svg.Append($"""<text x="{x}" y="{y}" fill="{color}" font-family="Arial, sans-serif" font-size="24" font-weight="700" text-anchor="middle" transform="rotate({rotate} {x} {y})">{text[i]}</text>""");
            }

            svg.Append("</svg>");
            return svg.ToString();
        }
    }
}
