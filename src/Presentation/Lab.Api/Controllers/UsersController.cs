using Lab.Application.Features.Users;
using Lab.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lab.Api.Controllers
{
    [Authorize(Policy = Policies.AdminOnly)]
    public class UsersController : BaseController
    {
        // GET api/users
        [HttpGet]
        public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(new GetUsersQuery(), cancellationToken));
    }
}
