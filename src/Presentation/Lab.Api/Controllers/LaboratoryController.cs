using Lab.Application.Features.Laboratory;
using Lab.Application.Features.Reports;
using Lab.Application.Features.Samples;
using Lab.Domain.Common;
using Lab.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lab.Api.Controllers
{
    // Har search POST hai: mareez ka naam aur mobile URL (aur access log) mein nahi jaata
    [Authorize(Policy = Policies.Samples)]
    public class SamplesController : BaseController
    {
        // POST api/samples/search
        [HttpPost("search")]
        public async Task<IActionResult> Search([FromBody] SearchSamplesQuery query, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(query, cancellationToken));

        // POST api/samples/waiting — jinka sample lena hai
        [HttpPost("waiting")]
        public async Task<IActionResult> Waiting([FromBody] SearchWaitingSamplesQuery query, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(query, cancellationToken));

        // POST api/samples
        [HttpPost]
        public async Task<IActionResult> Collect([FromBody] CollectSamplesCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command, cancellationToken));

        // POST api/samples/{id}/receive
        [HttpPost("{id:guid}/receive")]
        public async Task<IActionResult> Receive(Guid id, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(new ReceiveSampleCommand(id), cancellationToken));

        // POST api/samples/{id}/reject
        [HttpPost("{id:guid}/reject")]
        public async Task<IActionResult> Reject(Guid id, [FromBody] RejectSampleCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command with { Id = id }, cancellationToken));
    }

    [Authorize(Policy = Policies.Laboratory)]
    public class LaboratoryController : BaseController
    {
        // POST api/laboratory/search — stage: worklist, entry, verification...
        [HttpPost("search")]
        public async Task<IActionResult> Search([FromBody] SearchLabOrdersQuery query, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(query, cancellationToken));

        // POST api/laboratory/retests/search
        [HttpPost("retests/search")]
        public async Task<IActionResult> Retests([FromBody] SearchRetestsQuery query, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(query, cancellationToken));

        // GET api/laboratory/{id}
        [HttpGet("{id:guid}")]
        public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(new GetLabOrderQuery(id), cancellationToken));

        // PUT api/laboratory/{id}/assign
        [HttpPut("{id:guid}/assign")]
        public async Task<IActionResult> Assign(Guid id, [FromBody] AssignLabOrderCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command with { Id = id }, cancellationToken));

        // PUT api/laboratory/{id}/results
        [HttpPut("{id:guid}/results")]
        public async Task<IActionResult> SaveResults(Guid id, [FromBody] SaveResultsCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command with { Id = id }, cancellationToken));

        // POST api/laboratory/{id}/review — verify, approve, wapas bhejna, retest
        [HttpPost("{id:guid}/review")]
        [Authorize(Policy = Policies.ResultsVerify)]
        public async Task<IActionResult> Review(Guid id, [FromBody] ReviewLabOrderCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command with { Id = id }, cancellationToken));
    }

    [Authorize(Policy = Policies.ReportsView)]
    public class ReportsController : BaseController
    {
        // POST api/reports/search
        [HttpPost("search")]
        public async Task<IActionResult> Search([FromBody] SearchLabOrdersQuery query, CancellationToken cancellationToken)
            => OrderStages.ForReports.Contains(query.Stage)
                ? ReturnResult(await Mediator.Send(query, cancellationToken))
                : ReturnResult(ApiResponse<bool>.Fail("Select a valid stage", System.Net.HttpStatusCode.BadRequest));

        // GET api/reports/bookings/{bookingId}?orderId=
        [HttpGet("bookings/{bookingId:guid}")]
        public async Task<IActionResult> Get(Guid bookingId, [FromQuery] Guid? orderId, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(new GetReportQuery(bookingId, orderId), cancellationToken));

        // POST api/reports/templates/search
        [HttpPost("templates/search")]
        public async Task<IActionResult> Templates([FromBody] SearchReportTemplatesQuery query, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(query, cancellationToken));

        // POST api/reports/templates
        [HttpPost("templates")]
        [Authorize(Policy = Policies.AdminOnly)]
        public async Task<IActionResult> AddTemplate([FromBody] SaveReportTemplateCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command with { Id = null }, cancellationToken));

        // PUT api/reports/templates/{id}
        [HttpPut("templates/{id:guid}")]
        [Authorize(Policy = Policies.AdminOnly)]
        public async Task<IActionResult> UpdateTemplate(Guid id, [FromBody] SaveReportTemplateCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command with { Id = id }, cancellationToken));

        // DELETE api/reports/templates/{id}
        [HttpDelete("templates/{id:guid}")]
        [Authorize(Policy = Policies.AdminOnly)]
        public async Task<IActionResult> DeleteTemplate(Guid id, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(new DeleteReportTemplateCommand(id), cancellationToken));
    }
}
