using Lab.Application.Features.Settings;
using Lab.Application.Features.Staff;
using Lab.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lab.Api.Controllers
{
    [Authorize(Policy = Policies.AdminOnly)]
    public class SettingsController : BaseController
    {
        // GET api/settings
        [HttpGet]
        public async Task<IActionResult> Get(CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(new GetSettingsQuery(), cancellationToken));

        // PUT api/settings/profile
        [HttpPut("profile")]
        public async Task<IActionResult> Profile([FromBody] SaveProfileCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command, cancellationToken));

        // PUT api/settings/general
        [HttpPut("general")]
        public async Task<IActionResult> General([FromBody] SaveGeneralSettingsCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command, cancellationToken));

        // PUT api/settings/reports
        [HttpPut("reports")]
        public async Task<IActionResult> Reports([FromBody] SaveReportSettingsCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command, cancellationToken));

        // PUT api/settings/notifications
        [HttpPut("notifications")]
        public async Task<IActionResult> Notifications([FromBody] SaveNotificationSettingsCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command, cancellationToken));

        // POST api/settings/audit-logs/search
        [HttpPost("audit-logs/search")]
        public async Task<IActionResult> AuditLogs([FromBody] SearchAuditLogsQuery query, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(query, cancellationToken));
    }

    [Authorize(Policy = Policies.AdminOnly)]
    public class StaffController : BaseController
    {
        // POST api/staff/search
        [HttpPost("search")]
        public async Task<IActionResult> Search([FromBody] SearchStaffQuery query, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(query, cancellationToken));

        // GET api/staff/role-counts
        [HttpGet("role-counts")]
        public async Task<IActionResult> RoleCounts(CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(new GetRoleCountsQuery(), cancellationToken));

        // POST api/staff
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] SaveStaffCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command with { Id = null }, cancellationToken));

        // PUT api/staff/{id}
        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] SaveStaffCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command with { Id = id }, cancellationToken));
    }
}
