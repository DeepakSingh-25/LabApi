using Lab.Application.Features.LabTests;
using Lab.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lab.Api.Controllers
{
    // Dekhna: TestsView wale roles. Badalna: sirf Owner / Admin
    [Authorize(Policy = Policies.TestsView)]
    public class TestsController : BaseController
    {
        // POST api/tests/search
        [HttpPost("search")]
        public async Task<IActionResult> Search([FromBody] SearchLabTestsQuery query, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(query, cancellationToken));

        // POST api/tests
        [HttpPost]
        [Authorize(Policy = Policies.AdminOnly)]
        public async Task<IActionResult> Create([FromBody] SaveLabTestCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command with { Id = null }, cancellationToken));

        // PUT api/tests/{id}
        [HttpPut("{id:guid}")]
        [Authorize(Policy = Policies.AdminOnly)]
        public async Task<IActionResult> Update(Guid id, [FromBody] SaveLabTestCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command with { Id = id }, cancellationToken));

        // DELETE api/tests/{id}
        [HttpDelete("{id:guid}")]
        [Authorize(Policy = Policies.AdminOnly)]
        public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(new DeleteLabTestCommand(id), cancellationToken));
    }
}
