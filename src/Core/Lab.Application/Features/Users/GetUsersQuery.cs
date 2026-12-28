using Lab.Application.Features.Auth;
using Lab.Application.Interfaces.IRepository;
using Lab.Application.Interfaces.IService;
using Lab.Domain.Common;
using MediatR;
using System.Net;

namespace Lab.Application.Features.Users
{
    // Sab users ki list (sirf Admin — controller par policy lagi hai)
    // Sirf logged-in user ki apni company ke users
    public record GetUsersQuery : IRequest<ApiResponse<List<UserDto>>>;

    public class GetUsersQueryHandler(ICurrentUserService currentUser, IUserRepository users)
        : IRequestHandler<GetUsersQuery, ApiResponse<List<UserDto>>>
    {
        public async Task<ApiResponse<List<UserDto>>> Handle(GetUsersQuery request, CancellationToken cancellationToken)
        {
            if (currentUser.CompanyId is not { } companyId)
                return ApiResponse<List<UserDto>>.Fail("Company not linked. Please contact support.", HttpStatusCode.Conflict);

            var list = await users.GetByCompanyAsync(companyId, cancellationToken);
            return ApiResponse<List<UserDto>>.Success(list.Select(UserDto.From).ToList());
        }
    }
}
