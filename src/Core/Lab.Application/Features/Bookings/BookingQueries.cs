using FluentValidation;
using Lab.Application.Common.Validation;
using Lab.Application.Interfaces.IRepository;
using Lab.Application.Interfaces.IService;
using Lab.Domain.Common;
using Lab.Domain.Constants;
using MediatR;
using System.Net;

namespace Lab.Application.Features.Bookings
{
    public record SearchBookingsQuery(
        string? Text, string? Status, BookingView View = BookingView.All, DateOnly? From = null, DateOnly? To = null, int Skip = 0, int Take = 30)
        : IRequest<ApiResponse<DataGridResult<BookingDto>>>, IPagedQuery;

    public class SearchBookingsQueryValidator : PagedQueryValidator<SearchBookingsQuery>
    {
        public SearchBookingsQueryValidator()
        {
            RuleFor(x => x.Status).Must(s => s is null || BookingStatuses.All.Contains(s)).WithMessage("Select a valid Status");
            RuleFor(x => x.View).IsInEnum().WithMessage("Select a valid view");
        }
    }

    public class SearchBookingsQueryHandler(IBookingRepository bookings)
        : IRequestHandler<SearchBookingsQuery, ApiResponse<DataGridResult<BookingDto>>>
    {
        public async Task<ApiResponse<DataGridResult<BookingDto>>> Handle(SearchBookingsQuery request, CancellationToken cancellationToken)
        {
            var (rows, total) = await bookings.SearchAsync(
                new(request.Text, request.View, request.Status, request.From, request.To, request.Skip, request.Take), cancellationToken);
            return ApiResponse<DataGridResult<BookingDto>>.Success(new([.. rows.Select(BookingDto.From)], total));
        }
    }

    // Naye bill par lagne wala tax. Settings sirf Owner khol sakta hai, isliye alag
    public record GetTaxPercentQuery : IRequest<ApiResponse<decimal>>;

    public class GetTaxPercentQueryHandler(ISettingsRepository settings) : IRequestHandler<GetTaxPercentQuery, ApiResponse<decimal>>
    {
        public async Task<ApiResponse<decimal>> Handle(GetTaxPercentQuery request, CancellationToken cancellationToken) =>
            ApiResponse<decimal>.Success((await settings.GetAsync(cancellationToken)).TaxPercent);
    }

    // Bill chhapne ke liye
    public record GetInvoiceQuery(Guid BookingId) : IRequest<ApiResponse<InvoiceDto>>;

    public class GetInvoiceQueryHandler(
        IBookingRepository bookings, ICompanyRepository companies, ISettingsRepository settings, ICurrentUserService currentUser)
        : IRequestHandler<GetInvoiceQuery, ApiResponse<InvoiceDto>>
    {
        public async Task<ApiResponse<InvoiceDto>> Handle(GetInvoiceQuery request, CancellationToken cancellationToken)
        {
            var booking = await bookings.GetFullAsync(request.BookingId, cancellationToken);
            if (booking is null)
                return ApiResponse<InvoiceDto>.Fail("Invoice not found.", HttpStatusCode.NotFound);

            var company = await companies.GetByIdAsync(currentUser.CompanyId!.Value, cancellationToken);
            var lab = await settings.GetAsync(cancellationToken);
            return ApiResponse<InvoiceDto>.Success(new(
                LetterheadDto.From(company!, lab), BookingDto.From(booking),
                [.. booking.Payments.OrderBy(x => x.Sequence).Select(PaymentDto.From)], lab.InvoiceNote));
        }
    }
}
