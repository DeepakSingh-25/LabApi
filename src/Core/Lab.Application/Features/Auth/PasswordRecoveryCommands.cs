using FluentValidation;
using Lab.Application.Common;
using Lab.Application.Interfaces.IContext;
using Lab.Application.Interfaces.IRepository;
using Lab.Application.Interfaces.IService;
using Lab.Domain.Common;
using Lab.Domain.Constants;
using Lab.Domain.Entities;
using MediatR;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Lab.Application.Features.Auth;

public record ForgotPasswordCommand(string Email, Guid? CaptchaId = null, string? CaptchaAnswer = null) : IRequest<ApiResponse<string>>
{
    public string Email { get; init; } = (Email ?? "").Trim().ToLowerInvariant();
}

public class ForgotPasswordCommandValidator : AbstractValidator<ForgotPasswordCommand>
{
    public ForgotPasswordCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.CaptchaId).NotEmpty().WithMessage("Captcha is required.");
        RuleFor(x => x.CaptchaAnswer).NotEmpty().WithMessage("Captcha is required.").MaximumLength(16);
    }
}

public class ForgotPasswordCommandHandler(
    IUserRepository users, IOtpCodeRepository otpCodes, IUnitOfWork unitOfWork,
    IEmailSender emailSender, TimeProvider clock, ILogger<ForgotPasswordCommandHandler> logger, ICaptchaService captcha)
    : IRequestHandler<ForgotPasswordCommand, ApiResponse<string>>
{
    private const string Acknowledgment = "If this email has an account, a reset code has been sent.";

    public async Task<ApiResponse<string>> Handle(ForgotPasswordCommand request, CancellationToken cancellationToken)
    {
        // Captcha failure bhi same acknowledgment jaisa dikhta hai — email ka hona leak nahi hota
        if (!captcha.Validate(request.CaptchaId, request.CaptchaAnswer))
        {
            logger.LogWarning("Forgot-password blocked, captcha mismatch.");
            return ApiResponse<string>.Fail("The captcha text did not match. Try again.", HttpStatusCode.BadRequest);
        }

        var user = await users.GetByEmailAsync(request.Email, cancellationToken);
        if (user is not { IsActive: true })
            return ApiResponse<string>.Success(Acknowledgment);

        var now = clock.GetUtcNow().UtcDateTime;
        var latest = await otpCodes.GetLatestCreatedOnAsync(user.Email, OtpPurposes.PasswordReset, cancellationToken);
        if (latest is { } last && (now - last).TotalSeconds < 60)
            return ApiResponse<string>.Success(Acknowledgment);
        if (await otpCodes.CountCreatedSinceAsync(user.Email, OtpPurposes.PasswordReset, now.AddHours(-1), cancellationToken) >= 5)
            return ApiResponse<string>.Success(Acknowledgment);

        foreach (var pending in await otpCodes.GetUnconsumedAsync(user.Id, OtpPurposes.PasswordReset, cancellationToken))
            pending.ConsumedOn = now;

        var code = OtpGenerator.Generate();
        var otp = new OtpCode
        {
            UserId = user.Id, Email = user.Email, Purpose = OtpPurposes.PasswordReset,
            ExpiresOn = now.AddMinutes(10)
        };
        otp.CodeHash = OtpGenerator.Hash(otp.Id, code);
        await otpCodes.AddAsync(otp, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        try
        {
            await emailSender.SendAsync(user.Email, "LabFlow password reset code",
                $"Your password reset code is {code}. It expires in 10 minutes. If you did not request this, ignore this email.",
                CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogError("Password reset email failed. UserId {UserId}: {ErrorType}", user.Id, ex.GetType().Name);
        }
        return ApiResponse<string>.Success(Acknowledgment);
    }
}

public record ResetPasswordCommand(string Email, string OtpValue, string NewPassword) : IRequest<ApiResponse<string>>
{
    public string Email { get; init; } = (Email ?? "").Trim().ToLowerInvariant();
    public string OtpValue { get; init; } = (OtpValue ?? "").Trim();
    public string NewPassword { get; init; } = NewPassword ?? "";
}

public class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    private static readonly Regex PasswordRule = new(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&#])[A-Za-z\d@$!%*?&#]{8,}$", RegexOptions.Compiled);

    public ResetPasswordCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.OtpValue).Matches("^[0-9]{6}$").WithMessage("Enter the 6 digit code.");
        RuleFor(x => x.NewPassword).Must(p => PasswordRule.IsMatch(p))
            .WithMessage("Password must have 8+ characters with upper, lower, number and special character.");
    }
}

public class ResetPasswordCommandHandler(
    IUserRepository users, IOtpCodeRepository otpCodes, IRefreshTokenRepository refreshTokens,
    IPasswordHasher hasher, IUnitOfWork unitOfWork, IAuthSessionService sessions, TimeProvider clock)
    : IRequestHandler<ResetPasswordCommand, ApiResponse<string>>
{
    private const string InvalidCode = "Code invalid or expired. Request a new code.";

    public async Task<ApiResponse<string>> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        var user = await users.GetByEmailAsync(request.Email, cancellationToken);
        if (user is not { IsActive: true }) return Invalid();

        var latest = await otpCodes.GetLatestAsync(user.Id, OtpPurposes.PasswordReset, cancellationToken);
        var otp = latest is null ? null : await otpCodes.GetByIdAndPurposeAsync(latest.Id, OtpPurposes.PasswordReset, cancellationToken);
        var now = clock.GetUtcNow().UtcDateTime;
        if (otp is null || otp.ConsumedOn is not null || otp.ExpiresOn <= now || otp.Attempts >= OtpRules.MaxAttempts)
            return Invalid();

        var expected = Encoding.UTF8.GetBytes(otp.CodeHash);
        var actual = Encoding.UTF8.GetBytes(OtpGenerator.Hash(otp.Id, request.OtpValue));
        if (!CryptographicOperations.FixedTimeEquals(expected, actual))
        {
            otp.Attempts++;
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Invalid();
        }

        otp.VerifiedOn = now;
        otp.ConsumedOn = now;
        // The reset code proves ownership of the email, including for accounts
        // that have not completed their initial signup verification.
        if (!user.EmailVerified)
        {
            foreach (var signupOtp in await otpCodes.GetUnconsumedAsync(user.Id, OtpPurposes.Signup, cancellationToken))
                signupOtp.ConsumedOn = now;
            user.EmailVerified = true;
        }
        user.PasswordHash = hasher.Hash(request.NewPassword);
        user.PasswordChangedOn = now;
        user.FailedLoginCount = 0;
        user.LockoutEnd = null;
        foreach (var token in await refreshTokens.GetActiveByUserAsync(user.Id, cancellationToken))
            token.RevokedOn = now;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        sessions.ClearCookies();
        return ApiResponse<string>.Success("Password updated. Please sign in.");
    }

    private static ApiResponse<string> Invalid() => ApiResponse<string>.Fail(InvalidCode, HttpStatusCode.BadRequest);
}
