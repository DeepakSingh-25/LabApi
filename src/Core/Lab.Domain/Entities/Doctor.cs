using Lab.Domain.Common;

namespace Lab.Domain.Entities
{
    // Referring doctor — jo mareez ko lab bhejta hai. Lab ka apna Pathologist user hai, yahan nahi
    public class Doctor : BaseEntity, ICompanyOwned
    {
        public Guid CompanyId { get; set; }
        public Company? Company { get; set; }
        // Bina "Dr." ke; dikhate waqt web lagata hai
        public string Name { get; set; } = string.Empty;
        public string Specialization { get; set; } = string.Empty;
        // Hospital ya clinic ka naam
        public string? Hospital { get; set; }
        public string MobileNo { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? Address { get; set; }
        // Inactive = purani booking mein dikhe, nayi mein choose na ho
        public bool IsActive { get; set; } = true;
    }
}
