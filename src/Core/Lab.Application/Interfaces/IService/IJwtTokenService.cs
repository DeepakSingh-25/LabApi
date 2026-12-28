using Lab.Domain.Entities;

namespace Lab.Application.Interfaces.IService
{
    public interface IJwtTokenService
    {
        (string Token, DateTime ExpiresOn) CreateToken(User user);
    }
}
