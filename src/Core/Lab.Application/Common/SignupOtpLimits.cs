using Lab.Application.Interfaces.IRepository;
using Lab.Domain.Configurations;
using Lab.Domain.Constants;

namespace Lab.Application.Common
{
    // Naya Signup OTP banane se pehle limits — login aur resend dono yahi use karte hain
    // (warna login se baar-baar naya OTP lekar 5-attempt limit ghoom jaati)
    public static class SignupOtpLimits
    {
        public static string CooldownMessage(int seconds) => $"Please wait {seconds} seconds before requesting a new OTP.";

        // null = naya OTP ban sakta hai; warna 429 ka message
        public static async Task<string?> CheckAsync(
            IOtpCodeRepository otpCodes, string email, DateTime now, AuthConfig config, CancellationToken cancellationToken)
        {
            // Note: CreatedOn DbContext DateTime.UtcNow se set karta hai, compare TimeProvider ke now se
            var latest = await otpCodes.GetLatestCreatedOnAsync(email, OtpPurposes.Signup, cancellationToken);
            return Wait(latest, now, config)
                ?? TooMany(await otpCodes.CountCreatedSinceAsync(email, OtpPurposes.Signup, now.AddHours(-1), cancellationToken), config);
        }

        // Wahi limits, OTP se pehle wale signup ke liye
        public static async Task<string?> CheckAsync(
            IPendingSignupRepository signups, string email, DateTime now, AuthConfig config, CancellationToken cancellationToken) =>
            Wait(await signups.GetLatestCreatedOnAsync(email, cancellationToken), now, config)
                ?? TooMany(await signups.CountCreatedSinceAsync(email, now.AddHours(-1), cancellationToken), config);

        private static string? Wait(DateTime? latest, DateTime now, AuthConfig config) =>
            latest is { } lastCreated && (now - lastCreated).TotalSeconds < config.OtpResendCooldownSeconds
                ? CooldownMessage((int)Math.Ceiling(config.OtpResendCooldownSeconds - (now - lastCreated).TotalSeconds))
                : null;

        private static string? TooMany(int sentLastHour, AuthConfig config) =>
            sentLastHour >= config.OtpMaxPerHour ? "Too many OTP requests. Please try again later." : null;
    }
}
