using Lab.Application.Features.Billing;
using Lab.Application.Features.Bookings;
using Lab.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Lab.Api.Controllers
{
    // Search POST hai: mareez ka naam aur mobile URL (aur access log) mein nahi jaata
    [Authorize(Policy = Policies.BookingsView)]
    public class BookingsController : BaseController
    {
        // POST api/bookings/search
        [HttpPost("search")]
        public async Task<IActionResult> Search([FromBody] SearchBookingsQuery query, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(query, cancellationToken));

        // GET api/bookings/tax-percent
        [HttpGet("tax-percent")]
        [Authorize(Policy = Policies.BookingsEdit)]
        public async Task<IActionResult> TaxPercent(CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(new GetTaxPercentQuery(), cancellationToken));

        // GET api/bookings/{id}/invoice
        [HttpGet("{id:guid}/invoice")]
        public async Task<IActionResult> Invoice(Guid id, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(new GetInvoiceQuery(id), cancellationToken));

        // POST api/bookings
        [HttpPost]
        [Authorize(Policy = Policies.BookingsEdit)]
        public async Task<IActionResult> Create([FromBody] SaveBookingCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command with { Id = null }, cancellationToken));

        // PUT api/bookings/{id}
        [HttpPut("{id:guid}")]
        [Authorize(Policy = Policies.BookingsEdit)]
        public async Task<IActionResult> Update(Guid id, [FromBody] SaveBookingCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command with { Id = id }, cancellationToken));

        // POST api/bookings/{id}/cancel
        [HttpPost("{id:guid}/cancel")]
        [Authorize(Policy = Policies.BookingsEdit)]
        public async Task<IActionResult> Cancel(Guid id, [FromBody] CancelBookingCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command with { Id = id }, cancellationToken));
    }

    [Authorize(Policy = Policies.BillingEdit)]
    public class BillingController : BaseController
    {
        // POST api/billing/payments/search — IsRefund true ho to refunds
        [HttpPost("payments/search")]
        public async Task<IActionResult> Payments([FromBody] SearchPaymentsQuery query, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(query, cancellationToken));

        // POST api/billing/payments
        [HttpPost("payments")]
        public async Task<IActionResult> AddPayment([FromBody] AddPaymentCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command with { IsRefund = false }, cancellationToken));

        // POST api/billing/refunds
        [HttpPost("refunds")]
        [Authorize(Policy = Policies.RefundsEdit)]
        public async Task<IActionResult> AddRefund([FromBody] AddPaymentCommand command, CancellationToken cancellationToken)
            => ReturnResult(await Mediator.Send(command with { IsRefund = true }, cancellationToken));
    }
}
