using Lab.Domain.Common;

namespace Lab.Domain.Entities
{
    // Test ke andar jo cheez naapi jaati hai: CBC -> Hemoglobin, RBC, Platelets...
    public class TestParameter : BaseEntity, ICompanyOwned
    {
        public Guid CompanyId { get; set; }
        public Company? Company { get; set; }
        public Guid TestId { get; set; }
        public LabTest? Test { get; set; }
        public string Name { get; set; } = string.Empty;
        // Null = unit nahi hoti (INR, Blood Group)
        public string? Unit { get; set; }
        // Result isse kam / isse zyada ho to turant doctor ko batana hai. Normal range alag module hai
        public decimal? CriticalLow { get; set; }
        public decimal? CriticalHigh { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
