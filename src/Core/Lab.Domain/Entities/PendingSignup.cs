using Lab.Domain.Common;

namespace Lab.Domain.Entities
{
    // Signup form ka data jab tak email ka OTP sahi na aaye. User aur Company sahi OTP par hi bante hain.
    // Row ki Id hi otpId hai; har resend par nayi row banti hai (OtpCode jaisa).
    public class PendingSignup : BaseEntity
    {
        public string CompanyName { get; set; } = string.Empty;
        public string Labin { get; set; } = string.Empty;
        public string RegistrationType { get; set; } = string.Empty;
        public string State { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string MobileNo { get; set; } = string.Empty;
        // Row band (consumed) hote hi khali ho jaata hai
        public string PasswordHash { get; set; } = string.Empty;
        public string CodeHash { get; set; } = string.Empty;
        public DateTime ExpiresOn { get; set; }
        public int Attempts { get; set; }
        public DateTime? VerifiedOn { get; set; }
        public DateTime? ConsumedOn { get; set; }
    }
}
