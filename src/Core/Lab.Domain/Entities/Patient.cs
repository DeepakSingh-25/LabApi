using Lab.Domain.Common;

namespace Lab.Domain.Entities
{
    public class Patient : BaseEntity, ICompanyOwned
    {
        public Guid CompanyId { get; set; }
        public Company? Company { get; set; }
        // Lab ke andar 1001 se kram mein; delete hone par bhi number dobara nahi milta
        public int Number { get; set; }
        public string FirstName { get; set; } = string.Empty;
        // Kai logon ka ek hi naam hota hai
        public string? LastName { get; set; }
        public DateOnly DateOfBirth { get; set; }
        // Sirf umar pata thi: tareekh andaaze se nikali gayi hai
        public bool IsDobEstimated { get; set; }
        public string Gender { get; set; } = string.Empty;
        public string? BloodGroup { get; set; }
        public string MobileNo { get; set; } = string.Empty;
        public string? Email { get; set; }
        // Naam aur number, jaise likha gaya
        public string? EmergencyContact { get; set; }
        public string? Address { get; set; }
        public string? MedicalHistory { get; set; }
        public string? Allergies { get; set; }
        public bool IsActive { get; set; } = true;

        public string Code => $"PAT-{Number}";
    }
}
