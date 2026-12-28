using Lab.Application.Features.Packages;
using Lab.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lab.Api.Controllers
{
    // Dekhna: PackagesView wale roles. Badalna: sirf Owner / Admin
    [Authorize(Policy = Policies.PackagesView)]
    public class PackagesController : BaseController
    {
        // POST api/packages/search
        [HttpPost("search")]
        public async Task<IActionResult> Search([FromBody] SearchPackagesQuery query, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(query, cancellationToken));

        // POST api/packages
        [HttpPost]
        [Authorize(Policy = Policies.AdminOnly)]
        public async Task<IActionResult> Create([FromBody] SavePackageCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command with { Id = null }, cancellationToken));

        // PUT api/packages/{id}
        [HttpPut("{id:guid}")]
        [Authorize(Policy = Policies.AdminOnly)]
        public async Task<IActionResult> Update(Guid id, [FromBody] SavePackageCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command with { Id = id }, cancellationToken));

        // DELETE api/packages/{id}
        [HttpDelete("{id:guid}")]
        [Authorize(Policy = Policies.AdminOnly)]
        public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(new DeletePackageCommand(id), cancellationToken));
    }
}
