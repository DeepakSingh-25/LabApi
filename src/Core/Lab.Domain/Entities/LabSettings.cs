using Lab.Domain.Common;

namespace Lab.Domain.Entities
{
    // Ek lab ki ek row. Naam, pata, phone Company mein hain
    public class LabSettings : BaseEntity, ICompanyOwned
    {
        public Guid CompanyId { get; set; }
        // "data:image/png;base64,..."
        public string? Logo { get; set; }
        public string? Accreditation { get; set; }

        // Nayi booking par lagta hai
        public decimal TaxPercent { get; set; }
        public string? InvoiceNote { get; set; }

        // false = pathologist ke verify karte hi report approve
        public bool RequireApproval { get; set; } = true;
        public bool ShowRanges { get; set; } = true;
        public bool HighlightAbnormal { get; set; } = true;
        public string? ReportNote { get; set; }

        // Email tabhi jaata hai jab lab khud chalu kare
        public bool EmailBooking { get; set; }
        public bool EmailReport { get; set; }
        public bool EmailCritical { get; set; }
    }

    public class ReportTemplate : BaseEntity, ICompanyOwned
    {
        public Guid CompanyId { get; set; }
        public string Name { get; set; } = string.Empty;
        // Null = baaki sab categories ke liye
        public Guid? CategoryId { get; set; }
        public TestCategory? Category { get; set; }
        public string PageSize { get; set; } = "A4";
        public string? HeaderText { get; set; }
        public string? FooterText { get; set; }
        public bool ShowLogo { get; set; } = true;
        public bool ShowSignature { get; set; } = true;
        // "Dr. Meera Rao, MD Pathology"; khaali ho to approve karne wale ka naam
        public string? SignatureText { get; set; }
        public bool IsActive { get; set; } = true;
    }

    // Kisne kya badla. Sirf likha jaata hai; ApplicationDbContext badalne ya delete karne nahi deta
    public class AuditLog : ICompanyOwned
    {
        public long Id { get; set; }
        public Guid CompanyId { get; set; }
        public DateTime At { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string Module { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public string Record { get; set; } = string.Empty;
        public string? Details { get; set; }
    }
}
