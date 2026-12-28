using Lab.Application.Features.Insights;
using Lab.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lab.Api.Controllers
{
    [Authorize]
    public class DashboardController : BaseController
    {
        // GET api/dashboard/summary — har role; paisa aur mareez ke naam role ke hisaab se
        [HttpGet("summary")]
        public async Task<IActionResult> Summary([FromQuery] GetDashboardQuery query, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(query, cancellationToken));
    }

    public class AnalyticsController : BaseController
    {
        // GET api/analytics/revenue?from=&to=&byMonth=
        [HttpGet("revenue")]
        [Authorize(Policy = Policies.RevenueReports)]
        public async Task<IActionResult> Revenue([FromQuery] GetRevenueReportQuery query, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(query, cancellationToken));

        [HttpGet("patients")]
        [Authorize(Policy = Policies.RevenueReports)]
        public async Task<IActionResult> Patients([FromQuery] GetPatientReportQuery query, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(query, cancellationToken));

        [HttpGet("tests")]
        [Authorize(Policy = Policies.RevenueReports)]
        public async Task<IActionResult> Tests([FromQuery] GetTestReportQuery query, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(query, cancellationToken));

        [HttpGet("inventory")]
        [Authorize(Policy = Policies.InventoryReports)]
        public async Task<IActionResult> Inventory([FromQuery] GetStockReportQuery query, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(query, cancellationToken));

        // GET api/analytics/referrals — Doctors > Referrals
        [HttpGet("referrals")]
        [Authorize(Policy = Policies.DoctorsView)]
        public async Task<IActionResult> Referrals([FromQuery] GetReferralsQuery query, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(query, cancellationToken));

        // GET api/analytics/patients/{id}/history — Patients > History
        [HttpGet("patients/{id:guid}/history")]
        [Authorize(Policy = Policies.PatientsView)]
        public async Task<IActionResult> PatientHistory(Guid id, CancellationToken cancellationToken, [FromQuery] int skip = 0, [FromQuery] int take = 30)
            => ReturnResult(await Mediator.Send(new GetPatientHistoryQuery(id, skip, take), cancellationToken));
    }
}
