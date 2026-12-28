using Lab.Domain.Common;

namespace Lab.Domain.Entities
{
    // Kai tests ek saath, ek daam par: Full Body Checkup...
    // Alag-alag lene ka daam yahan nahi rakha: tests ke daam badalte hain, wo unhi se nikalta hai
    public class Package : BaseEntity, ICompanyOwned
    {
        public Guid CompanyId { get; set; }
        public Company? Company { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
        // Kharidne ke kitne din tak chalega; null = koi seema nahi
        public int? ValidityDays { get; set; }
        public string? Description { get; set; }
        // Inactive = purani booking mein dikhe, nayi mein choose na ho
        public bool IsActive { get; set; } = true;
        public List<LabTest> Tests { get; set; } = [];
    }
}
