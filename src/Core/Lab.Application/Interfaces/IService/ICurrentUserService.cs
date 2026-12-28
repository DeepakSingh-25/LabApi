namespace Lab.Application.Interfaces.IService
{
    // JWT token se logged-in user ki info
    public interface ICurrentUserService
    {
        Guid? UserId { get; }
        string? Email { get; }
        // Report aur log par dikhane ke liye
        string? Name => Email;
        string? Role { get; }
        // Login nahi hai ya legacy user (company linked nahi) => null
        Guid? CompanyId { get; }
    }
}
