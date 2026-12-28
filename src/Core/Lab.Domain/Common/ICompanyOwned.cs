namespace Lab.Domain.Common
{
    // Jis table ka data ek lab (company) ka apna hai, uski entity ye lagaye: Patient, Booking, Test...
    // Phir ApplicationDbContext khud har query ko logged-in user ki company tak rokta hai aur save par CompanyId bharta hai.
    public interface ICompanyOwned
    {
        Guid CompanyId { get; set; }
    }
}
