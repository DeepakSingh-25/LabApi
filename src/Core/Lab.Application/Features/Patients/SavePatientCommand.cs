using FluentValidation;
using Lab.Application.Common.Exceptions;
using Lab.Application.Common.Validation;
using Lab.Application.Interfaces.IContext;
using Lab.Application.Interfaces.IRepository;
using Lab.Application.Interfaces.IService;
using Lab.Domain.Common;
using Lab.Domain.Constants;
using Lab.Domain.Entities;
using MediatR;
using System.Net;

namespace Lab.Application.Features.Patients
{
    // 1. Request — add aur edit dono. Id null = naya patient (Id URL se aata hai, body se nahi)
    public record SavePatientCommand(
        string FirstName, string? LastName, DateOnly? DateOfBirth, bool IsDobEstimated, string Gender, string? BloodGroup,
        string MobileNo, string? Email, string? EmergencyContact, string? Address, string? MedicalHistory, string? Allergies,
        bool IsActive = true)
        : IRequest<ApiResponse<PatientDto>>
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public Guid? Id { get; init; }
        public string FirstName { get; init; } = (FirstName ?? "").Trim();
        public string? LastName { get; init; } = TrimOrNull(LastName);
        public string Gender { get; init; } = (Gender ?? "").Trim();
        public string? BloodGroup { get; init; } = TrimOrNull(BloodGroup);
        public string MobileNo { get; init; } = (MobileNo ?? "").Trim();
        public string? Email { get; init; } = TrimOrNull(Email)?.ToLowerInvariant();
        public string? EmergencyContact { get; init; } = TrimOrNull(EmergencyContact);
        public string? Address { get; init; } = TrimOrNull(Address);
        public string? MedicalHistory { get; init; } = TrimOrNull(MedicalHistory);
        public string? Allergies { get; init; } = TrimOrNull(Allergies);

        private static string? TrimOrNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    // 2. Validation
    public class SavePatientCommandValidator : AbstractValidator<SavePatientCommand>
    {
        private const int MaxAge = 120;

        public SavePatientCommandValidator(TimeProvider clock)
        {
            RuleLevelCascadeMode = CascadeMode.Stop;

            RuleFor(x => x.FirstName).NotEmpty().WithMessage("First Name is required")
                .MaximumLength(50).WithMessage("First Name must be 50 characters or fewer");

            RuleFor(x => x.LastName).MaximumLength(50).WithMessage("Last Name must be 50 characters or fewer");

            // +1 din: India mein subah 5:30 tak UTC ki tareekh pichhle din ki hoti hai
            RuleFor(x => x.DateOfBirth).NotNull().WithMessage("Date of Birth is required")
                .Must(d => d <= Today(clock).AddDays(1)).WithMessage("Date of Birth can't be in the future")
                .Must(d => d >= Today(clock).AddYears(-MaxAge).AddDays(-1)).WithMessage($"Date of Birth can't be more than {MaxAge} years ago");

            RuleFor(x => x.Gender).Must(g => Genders.OfPatients.Contains(g, StringComparer.Ordinal)).WithMessage("Select a valid Gender");

            RuleFor(x => x.BloodGroup).Must(b => b is null || BloodGroups.All.Contains(b, StringComparer.Ordinal))
                .WithMessage("Select a valid Blood Group");

            RuleFor(x => x.MobileNo).Must(ContactRules.IsMobile).WithMessage("Enter a valid 10 digit mobile number");

            RuleFor(x => x.Email).MaximumLength(256).WithMessage("Enter a valid Email")
                .Must(e => e is null || ContactRules.IsEmail(e)).WithMessage("Enter a valid Email");

            RuleFor(x => x.EmergencyContact).MaximumLength(100).WithMessage("Emergency Contact must be 100 characters or fewer");
            RuleFor(x => x.Address).MaximumLength(500).WithMessage("Address must be 500 characters or fewer");
            RuleFor(x => x.MedicalHistory).MaximumLength(1000).WithMessage("Medical History must be 1000 characters or fewer");
            RuleFor(x => x.Allergies).MaximumLength(500).WithMessage("Allergies must be 500 characters or fewer");
        }

        private static DateOnly Today(TimeProvider clock) => DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
    }

    // 3. Handler
    public class SavePatientCommandHandler(
        ICurrentUserService currentUser,
        IPatientRepository patients,
        IUnitOfWork unitOfWork)
        : IRequestHandler<SavePatientCommand, ApiResponse<PatientDto>>
    {
        private const int MaxNumberAttempts = 5;

        public async Task<ApiResponse<PatientDto>> Handle(SavePatientCommand request, CancellationToken cancellationToken)
        {
            if (currentUser.CompanyId is null)
                return Fail("Company not linked. Please contact support.", HttpStatusCode.Conflict);

            Patient patient;
            if (request.Id is { } id)
            {
                var existing = await patients.GetByIdAsync(id, cancellationToken);
                if (existing is null)
                    return Fail("Patient not found. It may have been deleted.", HttpStatusCode.NotFound);
                patient = existing;
            }
            else
            {
                patient = new Patient();
            }

            var same = await patients.FindSameAsync(request.FirstName, request.LastName, request.MobileNo, request.Id, cancellationToken);
            if (same is not null)
                return Fail($"{same.Code} already has this name and mobile number.", HttpStatusCode.Conflict);

            patient.FirstName = request.FirstName;
            patient.LastName = request.LastName;
            patient.DateOfBirth = request.DateOfBirth!.Value;
            patient.IsDobEstimated = request.IsDobEstimated;
            patient.Gender = request.Gender;
            patient.BloodGroup = request.BloodGroup;
            patient.MobileNo = request.MobileNo;
            patient.Email = request.Email;
            patient.EmergencyContact = request.EmergencyContact;
            patient.Address = request.Address;
            patient.MedicalHistory = request.MedicalHistory;
            patient.Allergies = request.Allergies;
            patient.IsActive = request.IsActive;

            if (request.Id is null)
            {
                patient.Number = await patients.NextNumberAsync(cancellationToken);
                await patients.AddAsync(patient, cancellationToken);
            }

            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    await unitOfWork.SaveChangesAsync(cancellationToken);
                    break;
                }
                // Do counter ek saath register karein to dono ko ek hi number milta hai; doosra agla number leta hai
                catch (DuplicateKeyException ex) when (ex.IndexName is DbIndexes.PatientNumber && attempt < MaxNumberAttempts)
                {
                    patient.Number = await patients.NextNumberAsync(cancellationToken);
                }
                catch (DuplicateKeyException ex) when (ex.IndexName is DbIndexes.PatientMobileName)
                {
                    return Fail("This patient is already registered with the same name and mobile number.", HttpStatusCode.Conflict);
                }
            }

            return request.Id is null
                ? ApiResponse<PatientDto>.Success(PatientDto.From(patient), "Patient added.", HttpStatusCode.Created)
                : ApiResponse<PatientDto>.Success(PatientDto.From(patient), "Patient updated.");
        }

        private static ApiResponse<PatientDto> Fail(string error, HttpStatusCode code) =>
            ApiResponse<PatientDto>.Fail(error, code);
    }
}
