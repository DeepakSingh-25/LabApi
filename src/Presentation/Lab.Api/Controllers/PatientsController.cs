using Lab.Application.Features.Patients;
using Lab.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lab.Api.Controllers
{
    // Dekhna: PatientsView. Add / edit: reception bhi. Delete: sirf Owner / Admin
    [Authorize(Policy = Policies.PatientsView)]
    public class PatientsController : BaseController
    {
        // POST api/patients/search — naam aur mobile URL mein nahi jaate, warna server ke access log mein likhe jaate
        [HttpPost("search")]
        public async Task<IActionResult> Search([FromBody] SearchPatientsQuery query, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(query, cancellationToken));

        // POST api/patients
        [HttpPost]
        [Authorize(Policy = Policies.PatientsEdit)]
        public async Task<IActionResult> Create([FromBody] SavePatientCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command with { Id = null }, cancellationToken));

        // PUT api/patients/{id}
        [HttpPut("{id:guid}")]
        [Authorize(Policy = Policies.PatientsEdit)]
        public async Task<IActionResult> Update(Guid id, [FromBody] SavePatientCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command with { Id = id }, cancellationToken));

        // DELETE api/patients/{id}
        [HttpDelete("{id:guid}")]
        [Authorize(Policy = Policies.AdminOnly)]
        public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(new DeletePatientCommand(id), cancellationToken));
    }
}
