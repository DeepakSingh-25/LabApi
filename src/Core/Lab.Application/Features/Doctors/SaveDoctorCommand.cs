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
using System.Text.RegularExpressions;

namespace Lab.Application.Features.Doctors
{
    // 1. Request — add aur edit dono. Id null = naya doctor (Id URL se aata hai, body se nahi)
    public partial record SaveDoctorCommand(
        string Name, string Specialization, string? Hospital, string MobileNo, string? Email, string? Address, bool IsActive = true)
        : IRequest<ApiResponse<DoctorDto>>
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public Guid? Id { get; init; }
        // "Dr. Sharma", "dr sharma", "Sharma" — teeno ek hi doctor
        public string Name { get; init; } = TitleRegex().Replace((Name ?? "").Trim(), "");
        public string Specialization { get; init; } = (Specialization ?? "").Trim();
        public string? Hospital { get; init; } = TrimOrNull(Hospital);
        public string MobileNo { get; init; } = (MobileNo ?? "").Trim();
        public string? Email { get; init; } = TrimOrNull(Email)?.ToLowerInvariant();
        public string? Address { get; init; } = TrimOrNull(Address);

        // Bindu ya space zaroori, taaki "Drishti" jaisa naam na kate
        [GeneratedRegex(@"^(dr(\.\s*|\s+|\z))+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex TitleRegex();

        private static string? TrimOrNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    // 2. Validation
    public class SaveDoctorCommandValidator : AbstractValidator<SaveDoctorCommand>
    {
        public SaveDoctorCommandValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;

            RuleFor(x => x.Name).NotEmpty().WithMessage("Doctor Name is required")
                .MaximumLength(100).WithMessage("Doctor Name must be 100 characters or fewer");

            RuleFor(x => x.Specialization).NotEmpty().WithMessage("Specialization is required")
                .MaximumLength(100).WithMessage("Specialization must be 100 characters or fewer");

            RuleFor(x => x.Hospital).MaximumLength(150).WithMessage("Hospital / Clinic must be 150 characters or fewer");

            RuleFor(x => x.MobileNo).Must(ContactRules.IsMobile).WithMessage("Enter a valid 10 digit mobile number");

            RuleFor(x => x.Email).MaximumLength(256).WithMessage("Enter a valid Email")
                .Must(e => e is null || ContactRules.IsEmail(e)).WithMessage("Enter a valid Email");

            RuleFor(x => x.Address).MaximumLength(500).WithMessage("Address must be 500 characters or fewer");
        }
    }

    // 3. Handler
    public class SaveDoctorCommandHandler(
        ICurrentUserService currentUser,
        IDoctorRepository doctors,
        IUnitOfWork unitOfWork)
        : IRequestHandler<SaveDoctorCommand, ApiResponse<DoctorDto>>
    {
        private const string AlreadyAdded = "This doctor is already in your list with the same mobile number.";

        public async Task<ApiResponse<DoctorDto>> Handle(SaveDoctorCommand request, CancellationToken cancellationToken)
        {
            if (currentUser.CompanyId is null)
                return Fail("Company not linked. Please contact support.", HttpStatusCode.Conflict);

            Doctor doctor;
            if (request.Id is { } id)
            {
                var existing = await doctors.GetByIdAsync(id, cancellationToken);
                if (existing is null)
                    return Fail("Doctor not found. It may have been deleted.", HttpStatusCode.NotFound);
                doctor = existing;
            }
            else
            {
                doctor = new Doctor();
            }

            if (await doctors.ExistsAsync(request.Name, request.MobileNo, request.Id, cancellationToken))
                return Fail(AlreadyAdded, HttpStatusCode.Conflict);

            doctor.Name = request.Name;
            doctor.Specialization = request.Specialization;
            doctor.Hospital = request.Hospital;
            doctor.MobileNo = request.MobileNo;
            doctor.Email = request.Email;
            doctor.Address = request.Address;
            doctor.IsActive = request.IsActive;
            if (request.Id is null)
                await doctors.AddAsync(doctor, cancellationToken);

            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (DuplicateKeyException ex) when (ex.IndexName is DbIndexes.DoctorMobileName)
            {
                // Do log ek saath save karein — unique index ne rok diya
                return Fail(AlreadyAdded, HttpStatusCode.Conflict);
            }

            return request.Id is null
                ? ApiResponse<DoctorDto>.Success(DoctorDto.From(doctor), "Doctor added.", HttpStatusCode.Created)
                : ApiResponse<DoctorDto>.Success(DoctorDto.From(doctor), "Doctor updated.");
        }

        private static ApiResponse<DoctorDto> Fail(string error, HttpStatusCode code) =>
            ApiResponse<DoctorDto>.Fail(error, code);
    }
}
