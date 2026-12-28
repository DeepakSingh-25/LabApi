using Lab.Application.Features.ReferenceRanges;
using Lab.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lab.Api.Controllers
{
    // Dekhna: TestsView wale roles. Badalna: sirf Owner / Admin
    [Route("api/tests/reference-ranges")]
    [Authorize(Policy = Policies.TestsView)]
    public class ReferenceRangesController : BaseController
    {
        // POST api/tests/reference-ranges/search
        [HttpPost("search")]
        public async Task<IActionResult> Search([FromBody] SearchReferenceRangesQuery query, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(query, cancellationToken));

        // POST api/tests/reference-ranges
        [HttpPost]
        [Authorize(Policy = Policies.AdminOnly)]
        public async Task<IActionResult> Create([FromBody] SaveReferenceRangeCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command with { Id = null }, cancellationToken));

        // PUT api/tests/reference-ranges/{id}
        [HttpPut("{id:guid}")]
        [Authorize(Policy = Policies.AdminOnly)]
        public async Task<IActionResult> Update(Guid id, [FromBody] SaveReferenceRangeCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command with { Id = id }, cancellationToken));

        // DELETE api/tests/reference-ranges/{id}
        [HttpDelete("{id:guid}")]
        [Authorize(Policy = Policies.AdminOnly)]
        public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(new DeleteReferenceRangeCommand(id), cancellationToken));
    }
}
