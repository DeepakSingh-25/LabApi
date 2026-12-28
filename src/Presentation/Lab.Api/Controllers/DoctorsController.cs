using Lab.Application.Features.Doctors;
using Lab.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lab.Api.Controllers
{
    // Dekhna: DoctorsView. Add / edit: reception bhi. Delete: sirf Owner / Admin
    [Authorize(Policy = Policies.DoctorsView)]
    public class DoctorsController : BaseController
    {
        // POST api/doctors/search
        [HttpPost("search")]
        public async Task<IActionResult> Search([FromBody] SearchDoctorsQuery query, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(query, cancellationToken));

        // POST api/doctors
        [HttpPost]
        [Authorize(Policy = Policies.DoctorsEdit)]
        public async Task<IActionResult> Create([FromBody] SaveDoctorCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command with { Id = null }, cancellationToken));

        // PUT api/doctors/{id}
        [HttpPut("{id:guid}")]
        [Authorize(Policy = Policies.DoctorsEdit)]
        public async Task<IActionResult> Update(Guid id, [FromBody] SaveDoctorCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command with { Id = id }, cancellationToken));

        // DELETE api/doctors/{id}
        [HttpDelete("{id:guid}")]
        [Authorize(Policy = Policies.AdminOnly)]
        public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(new DeleteDoctorCommand(id), cancellationToken));
    }
}
