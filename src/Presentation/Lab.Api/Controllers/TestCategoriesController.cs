using Lab.Application.Features.TestCategories;
using Lab.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lab.Api.Controllers
{
    // Dekhna: TestsView wale roles. Badalna: sirf Owner / Admin
    [Route("api/tests/categories")]
    [Authorize(Policy = Policies.TestsView)]
    public class TestCategoriesController : BaseController
    {
        // POST api/tests/categories/search
        [HttpPost("search")]
        public async Task<IActionResult> Search([FromBody] SearchTestCategoriesQuery query, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(query, cancellationToken));

        // POST api/tests/categories
        [HttpPost]
        [Authorize(Policy = Policies.AdminOnly)]
        public async Task<IActionResult> Create([FromBody] SaveTestCategoryCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command with { Id = null }, cancellationToken));

        // PUT api/tests/categories/{id}
        [HttpPut("{id:guid}")]
        [Authorize(Policy = Policies.AdminOnly)]
        public async Task<IActionResult> Update(Guid id, [FromBody] SaveTestCategoryCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command with { Id = id }, cancellationToken));

        // DELETE api/tests/categories/{id}
        [HttpDelete("{id:guid}")]
        [Authorize(Policy = Policies.AdminOnly)]
        public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(new DeleteTestCategoryCommand(id), cancellationToken));
    }
}
