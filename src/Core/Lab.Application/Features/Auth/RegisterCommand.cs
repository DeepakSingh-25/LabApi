using FluentValidation;
using Lab.Application.Interfaces.IService;
using Lab.Domain.Common;
using Lab.Domain.Constants;
using Lab.Domain.Entities;
using MediatR;
using System.Net;
using System.Net.Mail;
using System.Text.RegularExpressions;

namespace Lab.Application.Features.Auth
{
    // 1. Request — properties normalize hoti hain (Trim, email lowercase, labin uppercase). Password trim nahi hota.
    public record RegisterCommand(
        string CompanyName, string Labin, string RegistrationType, string State,
        string FirstName, string LastName, string MobileNo, string Email, string Password)
        : IRequest<ApiResponse<OtpSentDto>>
    {
        public string CompanyName { get; init; } = (CompanyName ?? "").Trim();
        public string Labin { get; init; } = (Labin ?? "").Trim().ToUpperInvariant();
        public string RegistrationType { get; init; } = (RegistrationType ?? "").Trim();
        public string State { get; init; } = (State ?? "").Trim();
        public string FirstName { get; init; } = (FirstName ?? "").Trim();
        public string LastName { get; init; } = (LastName ?? "").Trim();
        public string MobileNo { get; init; } = (MobileNo ?? "").Trim();
        public string Email { get; init; } = (Email ?? "").Trim().ToLowerInvariant();
        public string Password { get; init; } = Password ?? "";
    }

    // 2. Validation (ValidationBehavior apne aap chalata hai, handler tak galat data nahi aata)
    public partial class RegisterCommandValidator : AbstractValidator<RegisterCommand>
    {
        private static readonly string[] RegistrationTypes = ["Regular", "Composition", "SEZ", "Unregistered"];

        [GeneratedRegex("^[0-3][0-9][A-Z]{5}[0-9]{4}[A-Z][1-9A-Z]Z[0-9A-Z]$")]
        private static partial Regex LabinRegex();

        [GeneratedRegex("^[6-9][0-9]{9}$")]
        private static partial Regex MobileRegex();

        [GeneratedRegex(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@$!%*?&#])[A-Za-z\d@$!%*?&#]{8,}$", RegexOptions.ECMAScript)]
        private static partial Regex PasswordRegex();

        // Strict: ek hi address, koi separator / whitespace / display-name nahi
        private static bool IsStrictEmail(string e) =>
            MailAddress.TryCreate(e, out var m) && m.Address == e
            && e.IndexOfAny([',', ';', '<', '>', '"']) < 0 && !e.Any(char.IsWhiteSpace);

        public RegisterCommandValidator()
        {
            // Ek field ka pehla error aate hi baaki rules ruk jaate hain
            RuleLevelCascadeMode = CascadeMode.Stop;

            RuleFor(x => x.CompanyName).NotEmpty().WithMessage("Company Name is Required")
                .MaximumLength(100).WithMessage("Company Name is Required");

            RuleFor(x => x.Labin).NotEmpty().WithMessage("Enter a valid GSTIN")
                .Must(g => LabinRegex().IsMatch(g)).WithMessage("Enter a valid GSTIN");

            RuleFor(x => x.RegistrationType)
                .Must(t => RegistrationTypes.Contains(t, StringComparer.Ordinal))
                .WithMessage("Select a valid Registration Type");

            RuleFor(x => x.State).NotEmpty().WithMessage("Select a valid State")
                .Must(IndianStates.Contains).WithMessage("Select a valid State");

            // LABIN ke pehle 2 digit = state code (sirf jab labin aur state dono sahi ho)
            RuleFor(x => x)
                .Must(x => IndianStates.TryGetCode(x.State, out var code) && x.Labin[..2] == code)
                .WithMessage(x => $"This GSTIN is not of {x.State}. A GSTIN of {x.State} starts with {StateCode(x.State)}.")
                .When(x => LabinRegex().IsMatch(x.Labin) && IndianStates.Contains(x.State));

            RuleFor(x => x.FirstName).NotEmpty().WithMessage("First Name is Required")
                .MaximumLength(50).WithMessage("First Name is Required");

            RuleFor(x => x.LastName).NotEmpty().WithMessage("Last Name is Required")
                .MaximumLength(50).WithMessage("Last Name is Required");

            RuleFor(x => x.MobileNo)
                .Must(m => MobileRegex().IsMatch(m)).WithMessage("Enter a valid 10 digit mobile number");

            RuleFor(x => x.Email).NotEmpty().WithMessage("Enter a valid Email")
                .MaximumLength(256).WithMessage("Enter a valid Email")
                .Must(IsStrictEmail).WithMessage("Enter a valid Email");

            RuleFor(x => x.Password)
                .Must(p => PasswordRegex().IsMatch(p))
                .WithMessage("Password must have 8+ characters with upper, lower, number and special character");
        }

        private static string StateCode(string state) => IndianStates.TryGetCode(state, out var code) ? code : string.Empty;
    }

    // 3. Handler — abhi sirf pending signup; user aur company sahi OTP par bante hain (PendingSignups.CompleteAsync)
    public class RegisterCommandHandler(PendingSignups signups, IPasswordHasher hasher)
        : IRequestHandler<RegisterCommand, ApiResponse<OtpSentDto>>
    {
        public async Task<ApiResponse<OtpSentDto>> Handle(RegisterCommand request, CancellationToken cancellationToken)
        {
            if (await signups.FindDuplicateAsync(request.Email, request.MobileNo, request.Labin, cancellationToken) is { } taken)
                return ApiResponse<OtpSentDto>.Fail(taken, HttpStatusCode.Conflict);

            return await signups.SendAsync(new PendingSignup
            {
                CompanyName = request.CompanyName,
                Labin = request.Labin,
                RegistrationType = request.RegistrationType,
                State = IndianStates.GetCanonicalName(request.State) ?? request.State,
                FirstName = request.FirstName,
                LastName = request.LastName,
                Email = request.Email,
                MobileNo = request.MobileNo,
                PasswordHash = hasher.Hash(request.Password)
            }, HttpStatusCode.Created, cancellationToken);
        }
    }
}
