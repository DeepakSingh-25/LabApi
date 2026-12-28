using Lab.Domain.Entities;

namespace Lab.Application.Features.Patients
{
    public record PatientDto(
        Guid Id, string Code, string FirstName, string? LastName, DateOnly DateOfBirth, bool IsDobEstimated, string Gender,
        string? BloodGroup, string MobileNo, string? Email, string? EmergencyContact, string? Address,
        string? MedicalHistory, string? Allergies, bool IsActive, DateTime RegisteredOn)
    {
        public static PatientDto From(Patient x) => new(
            x.Id, x.Code, x.FirstName, x.LastName, x.DateOfBirth, x.IsDobEstimated, x.Gender,
            x.BloodGroup, x.MobileNo, x.Email, x.EmergencyContact, x.Address,
            x.MedicalHistory, x.Allergies, x.IsActive,
            // DB se Kind nahi aata; iske bina browser ise local samay samajh leta
            DateTime.SpecifyKind(x.CreatedOn, DateTimeKind.Utc));
    }
}
