using FluentValidation;
using Lab.Application.Common;
using Lab.Application.Common.Validation;
using Lab.Application.Interfaces.IContext;
using Lab.Application.Interfaces.IRepository;
using Lab.Application.Interfaces.IService;
using Lab.Domain.Common;
using Lab.Domain.Constants;
using Lab.Domain.Entities;
using MediatR;
using System.Net;
using System.Text.RegularExpressions;

namespace Lab.Application.Features.Settings
{
    // Settings ke chaaron page yahi ek jawab padhte hain
    public record SettingsDto(
        string LegalName, string Labin, string? LabName, string? Logo, string? Accreditation, string? AddressLine1, string? AddressLine2,
        string? City, string State, string? Pincode, string? Phone, string? Email, string? Website,
        decimal TaxPercent, string? InvoiceNote,
        bool RequireApproval, bool ShowRanges, bool HighlightAbnormal, string? ReportNote,
        bool EmailBooking, bool EmailReport, bool EmailCritical)
    {
        public static SettingsDto From(Company c, LabSettings s) => new(
            c.LegalName, c.Labin, c.TradeName, s.Logo, s.Accreditation, c.AddressLine1, c.AddressLine2, c.City, c.State, c.Pincode,
            c.Phone, c.Email, c.Website, s.TaxPercent, s.InvoiceNote, s.RequireApproval, s.ShowRanges, s.HighlightAbnormal, s.ReportNote,
            s.EmailBooking, s.EmailReport, s.EmailCritical);
    }

    public record GetSettingsQuery : IRequest<ApiResponse<SettingsDto>>;

    public class GetSettingsQueryHandler(ISettingsRepository settings, ICompanyRepository companies, ICurrentUserService currentUser)
        : IRequestHandler<GetSettingsQuery, ApiResponse<SettingsDto>>
    {
        public async Task<ApiResponse<SettingsDto>> Handle(GetSettingsQuery request, CancellationToken cancellationToken) =>
            currentUser.CompanyId is { } id && await companies.GetByIdAsync(id, cancellationToken) is { } company
                ? ApiResponse<SettingsDto>.Success(SettingsDto.From(company, await settings.GetAsync(cancellationToken)))
                : ApiResponse<SettingsDto>.Fail("Company not linked. Please contact support.", HttpStatusCode.Conflict);
    }

    // Har page apna hissa hi bhejta hai, taaki ek page doosre ka badlav na mitaye
    public record SaveProfileCommand(
        string? LabName, string? Logo, string? Accreditation, string? AddressLine1, string? AddressLine2, string? City, string? Pincode,
        string? Phone, string? Email, string? Website) : IRequest<ApiResponse<SettingsDto>>
    {
        public string? LabName { get; init; } = TrimOrNull(LabName);
        public string? Logo { get; init; } = TrimOrNull(Logo);
        public string? Accreditation { get; init; } = TrimOrNull(Accreditation);
        public string? AddressLine1 { get; init; } = TrimOrNull(AddressLine1);
        public string? AddressLine2 { get; init; } = TrimOrNull(AddressLine2);
        public string? City { get; init; } = TrimOrNull(City);
        public string? Pincode { get; init; } = TrimOrNull(Pincode);
        public string? Phone { get; init; } = TrimOrNull(Phone);
        public string? Email { get; init; } = TrimOrNull(Email)?.ToLowerInvariant();
        public string? Website { get; init; } = TrimOrNull(Website);

        internal static string? TrimOrNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    public record SaveGeneralSettingsCommand(decimal TaxPercent, string? InvoiceNote) : IRequest<ApiResponse<SettingsDto>>
    {
        public string? InvoiceNote { get; init; } = SaveProfileCommand.TrimOrNull(InvoiceNote);
    }

    public record SaveReportSettingsCommand(bool RequireApproval, bool ShowRanges, bool HighlightAbnormal, string? ReportNote)
        : IRequest<ApiResponse<SettingsDto>>
    {
        public string? ReportNote { get; init; } = SaveProfileCommand.TrimOrNull(ReportNote);
    }

    public record SaveNotificationSettingsCommand(bool EmailBooking, bool EmailReport, bool EmailCritical) : IRequest<ApiResponse<SettingsDto>>;

    public partial class SaveProfileCommandValidator : AbstractValidator<SaveProfileCommand>
    {
        // ~200 KB ki image base64 mein
        private const int MaxLogo = 280_000;

        // SVG nahi: usme script ho sakti hai
        [GeneratedRegex("^data:image/(png|jpeg|webp);base64,", RegexOptions.CultureInvariant)]
        private static partial Regex LogoRegex();

        [GeneratedRegex("^[1-9][0-9]{5}\\z")]
        private static partial Regex PincodeRegex();

        [GeneratedRegex("^[0-9+() -]{6,15}\\z")]
        private static partial Regex PhoneRegex();

        public SaveProfileCommandValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(x => x.LabName).NotEmpty().WithMessage("Lab Name is required").MaximumLength(100).WithMessage("Lab Name must be 100 characters or fewer");
            RuleFor(x => x.Logo).Must(IsLogo).WithMessage("The logo must be a PNG, JPG or WebP image of 200 KB or less");
            RuleFor(x => x.Accreditation).MaximumLength(200).WithMessage("Accreditation must be 200 characters or fewer");
            RuleFor(x => x.AddressLine1).MaximumLength(200).WithMessage("Address must be 200 characters or fewer");
            RuleFor(x => x.AddressLine2).MaximumLength(200).WithMessage("Address must be 200 characters or fewer");
            RuleFor(x => x.City).MaximumLength(100).WithMessage("City must be 100 characters or fewer");
            RuleFor(x => x.Pincode).Must(p => p is null || PincodeRegex().IsMatch(p)).WithMessage("Enter a valid 6 digit Pincode");
            RuleFor(x => x.Phone).Must(p => p is null || PhoneRegex().IsMatch(p)).WithMessage("Enter a valid Phone number");
            RuleFor(x => x.Email).MaximumLength(256).WithMessage("Enter a valid Email")
                .Must(e => e is null || ContactRules.IsEmail(e)).WithMessage("Enter a valid Email");
            RuleFor(x => x.Website).MaximumLength(200).WithMessage("Website must be 200 characters or fewer");
        }

        private static bool IsLogo(string? logo)
        {
            if (logo is null) return true;
            if (logo.Length > MaxLogo || LogoRegex().Match(logo) is not { Success: true } start) return false;
            return Convert.TryFromBase64String(logo[start.Length..], new byte[logo.Length], out var size) && size > 0;
        }
    }

    public class SaveGeneralSettingsCommandValidator : AbstractValidator<SaveGeneralSettingsCommand>
    {
        public SaveGeneralSettingsCommandValidator()
        {
            RuleFor(x => x.TaxPercent).Must(t => t is >= 0 and <= 100 && decimal.Round(t, 2) == t)
                .WithMessage("Tax must be from 0 to 100, with at most 2 decimal places");
            RuleFor(x => x.InvoiceNote).MaximumLength(500).WithMessage("Invoice Note must be 500 characters or fewer");
        }
    }

    public class SaveReportSettingsCommandValidator : AbstractValidator<SaveReportSettingsCommand>
    {
        public SaveReportSettingsCommandValidator() =>
            RuleFor(x => x.ReportNote).MaximumLength(500).WithMessage("Report Note must be 500 characters or fewer");
    }

    public class SaveSettingsHandler(
        ISettingsRepository settings, ICompanyRepository companies, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
        : IRequestHandler<SaveProfileCommand, ApiResponse<SettingsDto>>,
          IRequestHandler<SaveGeneralSettingsCommand, ApiResponse<SettingsDto>>,
          IRequestHandler<SaveReportSettingsCommand, ApiResponse<SettingsDto>>,
          IRequestHandler<SaveNotificationSettingsCommand, ApiResponse<SettingsDto>>
    {
        public Task<ApiResponse<SettingsDto>> Handle(SaveProfileCommand request, CancellationToken cancellationToken) =>
            SaveAsync((company, lab) =>
            {
                company.TradeName = request.LabName;
                company.AddressLine1 = request.AddressLine1;
                company.AddressLine2 = request.AddressLine2;
                company.City = request.City;
                company.Pincode = request.Pincode;
                company.Phone = request.Phone;
                company.Email = request.Email;
                company.Website = request.Website;
                lab.Logo = request.Logo;
                lab.Accreditation = request.Accreditation;
            }, "Lab profile updated.", cancellationToken);

        public Task<ApiResponse<SettingsDto>> Handle(SaveGeneralSettingsCommand request, CancellationToken cancellationToken) =>
            SaveAsync((_, lab) =>
            {
                lab.TaxPercent = request.TaxPercent;
                lab.InvoiceNote = request.InvoiceNote;
            }, "Settings updated.", cancellationToken);

        public Task<ApiResponse<SettingsDto>> Handle(SaveReportSettingsCommand request, CancellationToken cancellationToken) =>
            SaveAsync((_, lab) =>
            {
                lab.RequireApproval = request.RequireApproval;
                lab.ShowRanges = request.ShowRanges;
                lab.HighlightAbnormal = request.HighlightAbnormal;
                lab.ReportNote = request.ReportNote;
            }, "Report settings updated.", cancellationToken);

        public Task<ApiResponse<SettingsDto>> Handle(SaveNotificationSettingsCommand request, CancellationToken cancellationToken) =>
            SaveAsync((_, lab) =>
            {
                lab.EmailBooking = request.EmailBooking;
                lab.EmailReport = request.EmailReport;
                lab.EmailCritical = request.EmailCritical;
            }, "Notification settings updated.", cancellationToken);

        private async Task<ApiResponse<SettingsDto>> SaveAsync(Action<Company, LabSettings> change, string message, CancellationToken cancellationToken)
        {
            if (currentUser.CompanyId is not { } id || await companies.GetByIdAsync(id, cancellationToken) is not { } company)
                return ApiResponse<SettingsDto>.Fail("Company not linked. Please contact support.", HttpStatusCode.Conflict);
            var lab = await settings.GetForUpdateAsync(cancellationToken);
            change(company, lab);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return ApiResponse<SettingsDto>.Success(SettingsDto.From(company, lab), message);
        }
    }

    // ---- Audit logs ----
    public record AuditLogDto(long Id, DateTime At, string UserName, string Role, string Module, string Action, string Record, string? Details);

    public record SearchAuditLogsQuery(string? Text, string? Module, DateOnly? From = null, DateOnly? To = null, int Skip = 0, int Take = 30)
        : IRequest<ApiResponse<DataGridResult<AuditLogDto>>>, IPagedQuery;

    public class SearchAuditLogsQueryValidator : PagedQueryValidator<SearchAuditLogsQuery>
    {
        public SearchAuditLogsQueryValidator() => RuleFor(x => x.Module).MaximumLength(50).WithMessage("Select a valid module");
    }

    public class SearchAuditLogsQueryHandler(ISettingsRepository settings)
        : IRequestHandler<SearchAuditLogsQuery, ApiResponse<DataGridResult<AuditLogDto>>>
    {
        public async Task<ApiResponse<DataGridResult<AuditLogDto>>> Handle(SearchAuditLogsQuery request, CancellationToken cancellationToken)
        {
            var (rows, total) = await settings.SearchAuditAsync(request.Text, string.IsNullOrEmpty(request.Module) ? null : request.Module,
                request.From?.StartUtc(), request.To?.AddDays(1).StartUtc(), request.Skip, request.Take, cancellationToken);
            return ApiResponse<DataGridResult<AuditLogDto>>.Success(new([.. rows.Select(x => new AuditLogDto(
                x.Id, x.At.AsUtc(), x.UserName, x.Role, x.Module, x.Action, x.Record, x.Details))], total));
        }
    }
}
