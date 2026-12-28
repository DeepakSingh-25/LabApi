using Lab.Application.Common;
using Lab.Application.Common.Exceptions;
using Lab.Application.Interfaces.IContext;
using Lab.Application.Interfaces.IRepository;
using Lab.Application.Interfaces.IService;
using Lab.Domain.Common;
using Lab.Domain.Configurations;
using Lab.Domain.Constants;
using Lab.Domain.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net;

namespace Lab.Application.Features.Auth
{
    // OTP se pehle ka signup — register, login, resend aur verify chaaron yahi use karte hain.
    // User aur Company sirf CompleteAsync mein, sahi OTP par, ek hi save mein bante hain.
    public class PendingSignups(
        IPendingSignupRepository signups,
        IUserRepository users,
        ICompanyRepository companies,
        IUnitOfWork unitOfWork,
        IEmailSender emailSender,
        IOptions<AuthConfig> authOptions,
        TimeProvider clock,
        ILogger<PendingSignups> logger)
    {
        private const string EmailTaken = "Email is already registered. Please log in.";
        private const string MobileTaken = "Mobile number is already registered.";
        private const string LabinTaken = "A company with this GSTIN is already registered.";

        private DateTime Now => clock.GetUtcNow().UtcDateTime;

        public Task<PendingSignup?> FindAsync(Guid otpId, CancellationToken cancellationToken) =>
            signups.GetForUpdateAsync(otpId, cancellationToken);

        public Task<PendingSignup?> FindOpenAsync(string loginId, CancellationToken cancellationToken) =>
            signups.GetOpenAsync(loginId, cancellationToken);

        // Duplicate checks — isi order mein (Email -> Mobile -> GSTIN). null = sab khali hai
        public async Task<string?> FindDuplicateAsync(string email, string mobileNo, string labin, CancellationToken cancellationToken)
        {
            if (await users.EmailExistsAsync(email, cancellationToken)) return EmailTaken;
            if (await users.MobileExistsAsync(mobileNo, cancellationToken)) return MobileTaken;
            return await companies.LabinExistsAsync(labin, cancellationToken) ? LabinTaken : null;
        }

        // Naya code: isi email ka purana signup band, nayi row, phir mail
        public async Task<ApiResponse<OtpSentDto>> SendAsync(PendingSignup signup, HttpStatusCode code, CancellationToken cancellationToken)
        {
            var config = authOptions.Value;
            var now = Now;
            if (await SignupOtpLimits.CheckAsync(signups, signup.Email, now, config, cancellationToken) is { } limitMessage)
            {
                logger.LogWarning("Signup OTP limit hit for {SentTo}", Masking.MaskEmail(signup.Email));
                return ApiResponse<OtpSentDto>.Fail(limitMessage, HttpStatusCode.TooManyRequests);
            }

            if (await signups.GetOpenAsync(signup.Email, cancellationToken) is { } old) Close(old, now);

            // Plain code sirf email ke liye memory mein; DB mein hash jaata hai
            var otp = OtpGenerator.Generate();
            signup.CodeHash = OtpGenerator.Hash(signup.Id, otp);
            signup.ExpiresOn = now.AddMinutes(SignupOtp.ValidMinutes);
            await signups.AddAsync(signup, cancellationToken);
            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            // Do request ek saath aayi — doosri ne abhi code bhej diya
            catch (DuplicateKeyException ex) when (ex.IndexName == DbIndexes.PendingSignupOpen)
            {
                return ApiResponse<OtpSentDto>.Fail(
                    SignupOtpLimits.CooldownMessage(config.OtpResendCooldownSeconds), HttpStatusCode.TooManyRequests);
            }

            // Email save ke baad; fail ho to sirf log, response wahi rahega (user Resend karega)
            try
            {
                await emailSender.SendAsync(signup.Email, SignupOtp.EmailSubject, SignupOtp.EmailBody(otp), CancellationToken.None);
            }
            catch (Exception ex)
            {
                // Exception object nahi — Smtp exceptions recipient quote karte hain
                logger.LogError("Signup OTP email failed for {SentTo}: {ErrorType}", Masking.MaskEmail(signup.Email), ex.GetType().Name);
            }

            return ApiResponse<OtpSentDto>.Success(Sent(signup), code: code);
        }

        // Resend: purani row band ho chuki ho to usi email ka chalu signup. null = kuch chalu nahi
        public async Task<ApiResponse<OtpSentDto>?> ResendAsync(PendingSignup signup, CancellationToken cancellationToken)
        {
            if (await users.EmailExistsAsync(signup.Email, cancellationToken))
                return ApiResponse<OtpSentDto>.Fail("Email is already verified. Please log in.", HttpStatusCode.Conflict);

            var open = signup.ConsumedOn is null ? signup : await signups.GetOpenAsync(signup.Email, cancellationToken);
            return open is null ? null : await SendAsync(Copy(open), HttpStatusCode.OK, cancellationToken);
        }

        // Login: signup form bhara tha par OTP nahi dala. Chalu code ho to naya mail nahi (user Resend dabayega)
        public async Task<OtpSentDto> ResumeAsync(PendingSignup open, CancellationToken cancellationToken)
        {
            if (open.ExpiresOn > Now && open.Attempts < OtpRules.MaxAttempts) return Sent(open);
            // Limit lagi ho to purana otpId (verify pe Expired aayega)
            return (await SendAsync(Copy(open), HttpStatusCode.OK, cancellationToken)).Response ?? Sent(open);
        }

        // Sahi OTP — company aur user ek saath. Session nahi banta: user login screen se khud login karega
        public async Task<ApiResponse<OtpVerifyResultDto>> CompleteAsync(
            PendingSignup signup, string otpValue, CancellationToken cancellationToken)
        {
            var now = Now;
            if (signup.ConsumedOn is not null || signup.ExpiresOn <= now || signup.Attempts >= OtpRules.MaxAttempts)
                return ApiResponse<OtpVerifyResultDto>.Success(new OtpVerifyResultDto(OtpVerifyStatus.Expired));

            if (!OtpGenerator.Matches(signup.Id, otpValue, signup.CodeHash))
            {
                signup.Attempts++;
                await unitOfWork.SaveChangesAsync(cancellationToken);
                logger.LogWarning("Incorrect signup OTP. SignupId {SignupId}", signup.Id);
                return ApiResponse<OtpVerifyResultDto>.Success(new OtpVerifyResultDto(
                    OtpVerifyStatus.IncorrectOtp, AttemptsLeft: OtpRules.MaxAttempts - signup.Attempts));
            }

            // Form bharne ke baad kisi aur ne yahi email / mobile / GSTIN le liya ho
            if (await FindDuplicateAsync(signup.Email, signup.MobileNo, signup.Labin, cancellationToken) is { } taken)
                return ApiResponse<OtpVerifyResultDto>.Fail(taken, HttpStatusCode.Conflict);

            var company = new Company
            {
                LegalName = signup.CompanyName,
                Labin = signup.Labin,
                Pan = signup.Labin.Substring(2, 10),
                RegistrationType = signup.RegistrationType,
                State = signup.State,
                StateCode = signup.Labin[..2]
            };
            var user = new User
            {
                CompanyId = company.Id,
                Company = company,
                FirstName = signup.FirstName,
                LastName = signup.LastName,
                FullName = $"{signup.FirstName} {signup.LastName}",
                Email = signup.Email,
                MobileNo = signup.MobileNo,
                PasswordHash = signup.PasswordHash,
                Role = Roles.Owner,
                EmailVerified = true,
                OnboardingCompleted = false,
                IsActive = true
            };
            signup.VerifiedOn = now;
            Close(signup, now);

            await companies.AddAsync(company, cancellationToken);
            await users.AddAsync(user, cancellationToken);
            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (DuplicateKeyException ex) when (MapDuplicate(ex.IndexName) is not null)
            {
                // Do request ek saath aayi — unique index ne rok diya
                return ApiResponse<OtpVerifyResultDto>.Fail(MapDuplicate(ex.IndexName)!, HttpStatusCode.Conflict);
            }

            // User null = account ban gaya par login nahi hua (web login screen kholta hai)
            return ApiResponse<OtpVerifyResultDto>.Success(new OtpVerifyResultDto(OtpVerifyStatus.Success));
        }

        // Band row mein password ka hash rakhne ki zaroorat nahi
        private static void Close(PendingSignup signup, DateTime now)
        {
            signup.ConsumedOn = now;
            signup.PasswordHash = string.Empty;
        }

        private static PendingSignup Copy(PendingSignup from) => new()
        {
            CompanyName = from.CompanyName,
            Labin = from.Labin,
            RegistrationType = from.RegistrationType,
            State = from.State,
            FirstName = from.FirstName,
            LastName = from.LastName,
            Email = from.Email,
            MobileNo = from.MobileNo,
            PasswordHash = from.PasswordHash
        };

        // DB se aaya DateTime Kind=Unspecified hota hai — UTC mark karo taaki JSON mein "Z" aaye
        private static OtpSentDto Sent(PendingSignup signup) =>
            new(signup.Id, Masking.MaskEmail(signup.Email), DateTime.SpecifyKind(signup.ExpiresOn, DateTimeKind.Utc));

        // Index name -> message (unknown index par null, exception upar jayegi)
        private static string? MapDuplicate(string? indexName) => indexName switch
        {
            null => null,
            _ when indexName.Equals(DbIndexes.UserEmail, StringComparison.OrdinalIgnoreCase) => EmailTaken,
            _ when indexName.Equals(DbIndexes.UserMobile, StringComparison.OrdinalIgnoreCase) => MobileTaken,
            _ when indexName.Equals(DbIndexes.CompanyLabin, StringComparison.OrdinalIgnoreCase) => LabinTaken,
            _ => null
        };
    }
}
