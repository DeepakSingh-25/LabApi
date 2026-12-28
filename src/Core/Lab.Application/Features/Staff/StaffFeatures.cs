using FluentValidation;
using Lab.Application.Common;
using Lab.Application.Common.Exceptions;
using Lab.Application.Common.Validation;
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

namespace Lab.Application.Features.Staff
{
    public record StaffDto(
        Guid Id, string FirstName, string LastName, string FullName, string Email, string? MobileNo, string Role, string? Department,
        bool IsActive, bool HasSignedIn, bool IsYou, DateTime? LastLoginOn)
    {
        public static StaffDto From(User x, Guid? me) => new(
            x.Id, x.FirstName, x.LastName, x.FullName, x.Email, x.MobileNo, x.Role, x.Department, x.IsActive, x.EmailVerified, x.Id == me, x.LastLoginOn.AsUtc());
    }

    public record SearchStaffQuery(string? Text, string? Role = null, bool? IsActive = null, int Skip = 0, int Take = 30)
        : IRequest<ApiResponse<DataGridResult<StaffDto>>>, IPagedQuery;

    public class SearchStaffQueryValidator : PagedQueryValidator<SearchStaffQuery>;

    // Roles page: har role mein kitne chalu log
    public record GetRoleCountsQuery : IRequest<ApiResponse<Dictionary<string, int>>>;

    public class StaffQueryHandler(IUserRepository users, ICurrentUserService currentUser)
        : IRequestHandler<SearchStaffQuery, ApiResponse<DataGridResult<StaffDto>>>,
          IRequestHandler<GetRoleCountsQuery, ApiResponse<Dictionary<string, int>>>
    {
        public async Task<ApiResponse<DataGridResult<StaffDto>>> Handle(SearchStaffQuery request, CancellationToken cancellationToken)
        {
            if (currentUser.CompanyId is not { } companyId) return ApiResponse<DataGridResult<StaffDto>>.Success(new([], 0));
            var (rows, total) = await users.SearchAsync(
                companyId, request.Text, request.Role, request.IsActive, request.Skip, request.Take, cancellationToken);
            return ApiResponse<DataGridResult<StaffDto>>.Success(new([.. rows.Select(x => StaffDto.From(x, currentUser.UserId))], total));
        }

        public async Task<ApiResponse<Dictionary<string, int>>> Handle(GetRoleCountsQuery request, CancellationToken cancellationToken) =>
            ApiResponse<Dictionary<string, int>>.Success(
                currentUser.CompanyId is { } companyId ? await users.CountByRoleAsync(companyId, cancellationToken) : []);
    }

    // Password kahin nahi: naya staff "Forgot password" se apna khud banata hai
    public record SaveStaffCommand(
        string FirstName, string LastName, string Email, string? MobileNo, string Role, string? Department, bool IsActive = true)
        : IRequest<ApiResponse<StaffDto>>
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public Guid? Id { get; init; }
        public string FirstName { get; init; } = (FirstName ?? "").Trim();
        public string LastName { get; init; } = (LastName ?? "").Trim();
        public string Email { get; init; } = (Email ?? "").Trim().ToLowerInvariant();
        public string? MobileNo { get; init; } = string.IsNullOrWhiteSpace(MobileNo) ? null : MobileNo.Trim();
        public string? Department { get; init; } = string.IsNullOrWhiteSpace(Department) ? null : Department.Trim();
    }

    public class SaveStaffCommandValidator : AbstractValidator<SaveStaffCommand>
    {
        public SaveStaffCommandValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(x => x.FirstName).NotEmpty().WithMessage("First Name is required").MaximumLength(50).WithMessage("First Name must be 50 characters or fewer");
            RuleFor(x => x.LastName).NotEmpty().WithMessage("Last Name is required").MaximumLength(50).WithMessage("Last Name must be 50 characters or fewer");
            RuleFor(x => x.Email).NotEmpty().WithMessage("Email is required")
                .Must(e => e.Length <= 256 && ContactRules.IsEmail(e)).WithMessage("Enter a valid Email");
            RuleFor(x => x.MobileNo).Must(m => m is null || ContactRules.IsMobile(m)).WithMessage("Enter a valid 10 digit mobile number");
            RuleFor(x => x.Role).Must(r => Roles.All.Contains(r)).WithMessage("Select a valid Role");
            RuleFor(x => x.Department).MaximumLength(100).WithMessage("Department must be 100 characters or fewer");
        }
    }

    public class SaveStaffCommandHandler(
        IUserRepository users, IRefreshTokenRepository refreshTokens, ICompanyRepository companies, IPasswordHasher hasher,
        ICurrentUserService currentUser, IUnitOfWork unitOfWork, IEmailSender email, TimeProvider clock, ILogger<SaveStaffCommandHandler> logger)
        : IRequestHandler<SaveStaffCommand, ApiResponse<StaffDto>>
    {
        private const string EmailTaken = "This email is already registered.";
        private const string MobileTaken = "This mobile number is already registered.";

        public async Task<ApiResponse<StaffDto>> Handle(SaveStaffCommand request, CancellationToken cancellationToken)
        {
            if (currentUser.CompanyId is not { } companyId)
                return Fail("Company not linked. Please contact support.", HttpStatusCode.Conflict);

            var isNew = request.Id is null;
            var user = isNew ? new User { CompanyId = companyId } : await users.GetByIdAsync(request.Id!.Value, cancellationToken);
            // User par company filter apne aap nahi lagta
            if (user is null || user.CompanyId != companyId) return Fail("Staff member not found.", HttpStatusCode.NotFound);

            if (user.Id == currentUser.UserId && (request.Role != user.Role || !request.IsActive))
                return Fail("You can't change your own role or set yourself to Inactive.", HttpStatusCode.Conflict);
            if (user.Email != request.Email)
            {
                // Isi email se password reset hota hai
                if (!isNew && user.EmailVerified) return Fail("The email can't be changed after the person has signed in.", HttpStatusCode.Conflict);
                if (await users.EmailExistsAsync(request.Email, cancellationToken)) return Fail(EmailTaken, HttpStatusCode.Conflict);
            }
            if (request.MobileNo is { } mobile && mobile != user.MobileNo && await users.MobileExistsAsync(mobile, cancellationToken))
                return Fail(MobileTaken, HttpStatusCode.Conflict);

            var accessChanged = !isNew && (user.Role != request.Role || (user.IsActive && !request.IsActive));
            user.FirstName = request.FirstName;
            user.LastName = request.LastName;
            user.FullName = $"{request.FirstName} {request.LastName}";
            user.Email = request.Email;
            user.MobileNo = request.MobileNo;
            user.Role = request.Role;
            user.Department = request.Department;
            user.IsActive = request.IsActive;

            if (isNew)
            {
                // Kisi ko pata nahi, isliye isse login nahi ho sakta
                user.PasswordHash = hasher.Hash(Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
                user.OnboardingCompleted = true;
                await users.AddAsync(user, cancellationToken);
            }
            else if (accessChanged)
            {
                foreach (var token in await refreshTokens.GetActiveByUserAsync(user.Id, cancellationToken))
                    token.RevokedOn = clock.UtcNow();
            }

            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (DuplicateKeyException ex) when (ex.IndexName is DbIndexes.UserEmail or DbIndexes.UserMobile)
            {
                return Fail(ex.IndexName is DbIndexes.UserEmail ? EmailTaken : MobileTaken, HttpStatusCode.Conflict);
            }

            var message = isNew ? "Staff member added." : "Staff member updated.";
            if (isNew) message += await InviteAsync(user, companyId, cancellationToken)
                ? " They were emailed how to set a password." : " Ask them to set a password with Forgot password on the login page.";
            return ApiResponse<StaffDto>.Success(StaffDto.From(user, currentUser.UserId), message, isNew ? HttpStatusCode.Created : HttpStatusCode.OK);
        }

        private async Task<bool> InviteAsync(User user, Guid companyId, CancellationToken cancellationToken)
        {
            var lab = await companies.GetByIdAsync(companyId, cancellationToken);
            try
            {
                await email.SendAsync(user.Email, "Your LabFlow account",
                    $"{lab?.TradeName ?? lab?.LegalName} has added you to LabFlow as {user.Role}. " +
                    "To start, open the login page, choose Forgot password, enter this email address and set your own password.", CancellationToken.None);
                return true;
            }
            catch (Exception ex)
            {
                logger.LogError("Staff invite email failed: {ErrorType}", ex.GetType().Name);
                return false;
            }
        }

        private static ApiResponse<StaffDto> Fail(string error, HttpStatusCode code) => ApiResponse<StaffDto>.Fail(error, code);
    }
}
