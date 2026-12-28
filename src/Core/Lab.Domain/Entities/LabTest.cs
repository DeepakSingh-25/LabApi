using Lab.Domain.Common;

namespace Lab.Domain.Entities
{
    // Lab jo test karti hai: CBC, Lipid Profile... (naam LabTest, taaki unit test wale "Test" se na mile)
    public class LabTest : BaseEntity, ICompanyOwned
    {
        public Guid CompanyId { get; set; }
        public Company? Company { get; set; }
        public Guid CategoryId { get; set; }
        public TestCategory? Category { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        // SampleTypes.All mein se ek
        public string SampleType { get; set; } = string.Empty;
        public string? Container { get; set; }
        public decimal Price { get; set; }
        // Report kitne ghante mein; ghante rakhe hain taaki baad mein late report nikal sakein
        public int? TurnaroundHours { get; set; }
        public string? Preparation { get; set; }
        // Inactive = purani booking mein dikhe, nayi mein choose na ho
        public bool IsActive { get; set; } = true;
    }
}
