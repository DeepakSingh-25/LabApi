using Lab.Application.Interfaces.IService;
using Lab.Domain.Constants;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace Lab.Persistence.Service
{
    public class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
    {
        private ClaimsPrincipal? User => httpContextAccessor.HttpContext?.User;

        public Guid? UserId => Guid.TryParse(User?.FindFirst(AppClaims.UserId)?.Value, out var id) ? id : null;
        public string? Email => User?.FindFirst(AppClaims.Email)?.Value;
        public string? Role => User?.FindFirst(AppClaims.Role)?.Value;
        public string? Name => User?.FindFirst(AppClaims.Name)?.Value ?? Email;
        public Guid? CompanyId => Guid.TryParse(User?.FindFirst(AppClaims.CompanyId)?.Value, out var id) ? id : null;
    }
}
