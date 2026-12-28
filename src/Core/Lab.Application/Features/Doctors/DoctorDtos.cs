using Lab.Domain.Entities;

namespace Lab.Application.Features.Doctors
{
    public record DoctorDto(
        Guid Id, string Name, string Specialization, string? Hospital,
        string MobileNo, string? Email, string? Address, bool IsActive)
    {
        public static DoctorDto From(Doctor x) => new(
            x.Id, x.Name, x.Specialization, x.Hospital, x.MobileNo, x.Email, x.Address, x.IsActive);
    }
}
