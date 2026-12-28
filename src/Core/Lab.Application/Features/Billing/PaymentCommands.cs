using FluentValidation;
using Lab.Application.Common;
using Lab.Application.Common.Exceptions;
using Lab.Application.Common.Validation;
using Lab.Application.Features.Bookings;
using Lab.Application.Interfaces.IContext;
using Lab.Application.Interfaces.IRepository;
using Lab.Domain.Common;
using Lab.Domain.Constants;
using MediatR;
using System.Net;

namespace Lab.Application.Features.Billing
{
    public record SearchPaymentsQuery(
        string? Text, bool IsRefund = false, DateOnly? From = null, DateOnly? To = null, int Skip = 0, int Take = 30)
        : IRequest<ApiResponse<DataGridResult<PaymentDto>>>, IPagedQuery;

    public class SearchPaymentsQueryValidator : PagedQueryValidator<SearchPaymentsQuery>;

    public class SearchPaymentsQueryHandler(IBookingRepository bookings)
        : IRequestHandler<SearchPaymentsQuery, ApiResponse<DataGridResult<PaymentDto>>>
    {
        public async Task<ApiResponse<DataGridResult<PaymentDto>>> Handle(SearchPaymentsQuery request, CancellationToken cancellationToken)
        {
            var (rows, total) = await bookings.SearchPaymentsAsync(
                request.Text, request.IsRefund, request.From, request.To, request.Skip, request.Take, cancellationToken);
            return ApiResponse<DataGridResult<PaymentDto>>.Success(new([.. rows.Select(PaymentDto.From)], total));
        }
    }

    // RefundReason ho to refund, warna payment
    public record AddPaymentCommand(Guid? BookingId, decimal? Amount, string Method, DateOnly? PaidOn, string? Reference, string? RefundReason)
        : IRequest<ApiResponse<PaymentDto>>
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public bool IsRefund { get; init; }
        public string? Reference { get; init; } = string.IsNullOrWhiteSpace(Reference) ? null : Reference.Trim();
        public string? RefundReason { get; init; } = string.IsNullOrWhiteSpace(RefundReason) ? null : RefundReason.Trim();
    }

    public class AddPaymentCommandValidator : AbstractValidator<AddPaymentCommand>
    {
        public AddPaymentCommandValidator(TimeProvider clock)
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(x => x.BookingId).NotEmpty().WithMessage("Select an invoice");
            RuleFor(x => x.Amount).NotNull().WithMessage("Amount is required")
                .Must(a => a > 0 && SaveBookingCommandValidator.IsMoney(a.Value)).WithMessage("Amount must be more than 0, with at most 2 decimal places");
            RuleFor(x => x.Method).Must(m => PaymentMethods.All.Contains(m)).WithMessage("Select a valid Payment Method");
            RuleFor(x => x.PaidOn).NotNull().WithMessage("Date is required")
                .Must(d => d <= clock.Today() && d >= clock.Today().AddYears(-1)).WithMessage("The date can't be in the future or more than a year ago");
            RuleFor(x => x.Reference).MaximumLength(100).WithMessage("Reference must be 100 characters or fewer");
            RuleFor(x => x.RefundReason).NotEmpty().When(x => x.IsRefund).WithMessage("Refund Reason is required")
                .MaximumLength(300).WithMessage("Refund Reason must be 300 characters or fewer");
        }
    }

    public class AddPaymentCommandHandler(IBookingRepository bookings, IUnitOfWork unitOfWork)
        : IRequestHandler<AddPaymentCommand, ApiResponse<PaymentDto>>
    {
        public async Task<ApiResponse<PaymentDto>> Handle(AddPaymentCommand request, CancellationToken cancellationToken)
        {
            var booking = await bookings.GetFullAsync(request.BookingId!.Value, cancellationToken);
            if (booking is null) return Fail("Invoice not found.", HttpStatusCode.NotFound);

            var limit = request.IsRefund ? booking.Refundable : booking.Balance;
            if (limit == 0)
                return Fail(request.IsRefund ? "Nothing is left to refund on this invoice."
                    : booking.IsCancelled ? "This booking is cancelled, so no payment is due." : "This invoice is already paid in full.", HttpStatusCode.Conflict);
            if (request.Amount > limit)
                return Fail($"At most Rs {limit:0.##} can be {(request.IsRefund ? "refunded" : "collected")} on this invoice.", HttpStatusCode.BadRequest);

            var payment = booking.AddPayment(
                request.Amount!.Value, request.Method, request.PaidOn!.Value, request.Reference, request.IsRefund ? request.RefundReason : null);
            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (DuplicateKeyException)
            {
                return Fail("Someone else just recorded a payment on this invoice. Reload and check the balance.", HttpStatusCode.Conflict);
            }

            payment.Booking = booking;
            return ApiResponse<PaymentDto>.Success(PaymentDto.From(payment), request.IsRefund ? "Refund recorded." : "Payment recorded.", HttpStatusCode.Created);
        }

        private static ApiResponse<PaymentDto> Fail(string error, HttpStatusCode code) => ApiResponse<PaymentDto>.Fail(error, code);
    }
}
