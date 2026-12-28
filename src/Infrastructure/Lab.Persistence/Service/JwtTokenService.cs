using Lab.Application.Interfaces.IService;
using Lab.Domain.Configurations;
using Lab.Domain.Constants;
using Lab.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text;

namespace Lab.Persistence.Service
{
    public class JwtTokenService(IOptions<JwtConfig> jwtOptions) : IJwtTokenService
    {
        private readonly JwtConfig _jwt = jwtOptions.Value;

        public (string Token, DateTime ExpiresOn) CreateToken(User user)
        {
            var expiresOn = DateTime.UtcNow.AddMinutes(_jwt.Expiry);
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key));

            List<Claim> claims =
            [
                new(AppClaims.UserId, user.Id.ToString()),
                new(AppClaims.Email, user.Email),
                new(AppClaims.Name, user.FullName),
                new(AppClaims.Role, user.Role)
            ];
            if (user.CompanyId is { } companyId)
                claims.Add(new Claim(AppClaims.CompanyId, companyId.ToString()));

            var descriptor = new SecurityTokenDescriptor
            {
                Issuer = _jwt.Issuer,
                Audience = _jwt.Audience,
                Expires = expiresOn,
                SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256),
                Subject = new ClaimsIdentity(claims)
            };

            return (new JsonWebTokenHandler().CreateToken(descriptor), expiresOn);
        }
    }
}
