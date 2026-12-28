using Lab.Domain.Common;

namespace Lab.Domain.Entities
{
    // Test ka group / department: Hematology, Biochemistry... Har lab ki apni list
    public class TestCategory : BaseEntity, ICompanyOwned
    {
        public Guid CompanyId { get; set; }
        public Company? Company { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        // Inactive = purane record mein dikhe, naye test mein choose na ho
        public bool IsActive { get; set; } = true;
    }
}
