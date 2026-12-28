using Lab.Application.Features.TestParameters;
using Lab.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lab.Api.Controllers
{
    // Dekhna: TestsView wale roles. Badalna: sirf Owner / Admin
    [Route("api/tests/parameters")]
    [Authorize(Policy = Policies.TestsView)]
    public class TestParametersController : BaseController
    {
        // POST api/tests/parameters/search
        [HttpPost("search")]
        public async Task<IActionResult> Search([FromBody] SearchTestParametersQuery query, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(query, cancellationToken));

        // POST api/tests/parameters
        [HttpPost]
        [Authorize(Policy = Policies.AdminOnly)]
        public async Task<IActionResult> Create([FromBody] SaveTestParameterCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command with { Id = null }, cancellationToken));

        // PUT api/tests/parameters/{id}
        [HttpPut("{id:guid}")]
        [Authorize(Policy = Policies.AdminOnly)]
        public async Task<IActionResult> Update(Guid id, [FromBody] SaveTestParameterCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command with { Id = id }, cancellationToken));

        // DELETE api/tests/parameters/{id}
        [HttpDelete("{id:guid}")]
        [Authorize(Policy = Policies.AdminOnly)]
        public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(new DeleteTestParameterCommand(id), cancellationToken));
    }
}
