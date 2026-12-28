using FluentValidation;
using Lab.Application.Common;
using Lab.Application.Features.Bookings;
using Lab.Application.Features.Laboratory;
using Lab.Application.Interfaces.IRepository;
using Lab.Application.Interfaces.IService;
using Lab.Domain.Common;
using Lab.Domain.Constants;
using Lab.Domain.Entities;
using MediatR;
using System.Globalization;
using System.Net;

namespace Lab.Application.Features.Insights
{
    public interface IPeriodQuery
    {
        DateOnly From { get; }
        DateOnly To { get; }
    }

    // Take na ho to saari rows (Excel file ke liye)
    public interface IReportQuery : IPeriodQuery
    {
        int Skip { get; }
        int? Take { get; }
    }

    public abstract class ReportQueryValidator<T> : PeriodQueryValidator<T> where T : IReportQuery
    {
        protected ReportQueryValidator()
        {
            RuleFor(x => x.Skip).GreaterThanOrEqualTo(0).WithMessage("Skip can't be negative");
            RuleFor(x => x.Take).InclusiveBetween(1, 100).WithMessage("Take must be from 1 to 100");
        }
    }

    public abstract class PeriodQueryValidator<T> : AbstractValidator<T> where T : IPeriodQuery
    {
        protected PeriodQueryValidator() =>
            RuleFor(x => x).Must(x => x.From <= x.To).WithMessage("The From date can't be after the To date")
                .Must(x => x.To.DayNumber - x.From.DayNumber <= 366 * 5).WithMessage("Select a period of 5 years or less");
    }

    // ---- Dashboard ----
    // Tareekh na ho to pichhle 30 din (rozana graph 7 din)
    public record GetDashboardQuery(DateOnly? FromDate, DateOnly? ToDate) : IRequest<ApiResponse<DashboardDto>>;

    public class GetDashboardQueryValidator : AbstractValidator<GetDashboardQuery>
    {
        public GetDashboardQueryValidator() =>
            RuleFor(x => x).Must(x => x.FromDate is null || x.ToDate is null || x.FromDate <= x.ToDate).WithMessage("The From date can't be after the To date");
    }

    public class GetDashboardQueryHandler(
        IInsightsRepository insights, IBookingRepository bookings, ILabOrderRepository orders, ICurrentUserService currentUser, TimeProvider clock)
        : IRequestHandler<GetDashboardQuery, ApiResponse<DashboardDto>>
    {
        private const int ListSize = 5;
        private const int MaxDays = 31;

        public async Task<ApiResponse<DashboardDto>> Handle(GetDashboardQuery request, CancellationToken cancellationToken)
        {
            var today = clock.Today();
            var to = request.ToDate ?? today;
            var from = request.FromDate ?? to.AddDays(-29);
            if (from > to) from = to;
            var dailyFrom = request.FromDate is null ? to.AddDays(-6) : from;
            if (to.DayNumber - dailyFrom.DayNumber >= MaxDays) dailyFrom = to.AddDays(1 - MaxDays);

            var role = currentUser.Role ?? "";
            var counts = await insights.CountAsync(today, cancellationToken);
            var perDay = await insights.PatientsPerDayAsync(dailyFrom, to, cancellationToken);
            var days = Enumerable.Range(0, to.DayNumber - dailyFrom.DayNumber + 1).Select(dailyFrom.AddDays).ToList();
            var statuses = await insights.BookingStatusesAsync(from, to, cancellationToken);
            var categories = await insights.TestCategoriesAsync(from, to, cancellationToken);

            decimal? todayRevenue = null;
            var monthly = SeriesDto.Empty;
            if (role is Roles.Owner or Roles.Accountant)
            {
                var firstMonth = new DateOnly(to.Year, to.Month, 1).AddMonths(-11);
                var collected = await insights.CollectedPerDayAsync(firstMonth, to > today ? to : today, cancellationToken);
                todayRevenue = collected.GetValueOrDefault(today);
                var months = Enumerable.Range(0, 12).Select(firstMonth.AddMonths).ToList();
                // Graph hazaar rupaye mein hai
                monthly = new([.. months.Select(m => Text(m, "MMM"))], [.. months.Select(m => decimal.Round(
                    collected.Where(x => x.Key.Year == m.Year && x.Key.Month == m.Month).Sum(x => x.Value) / 1000, 2))]);
                if (monthly.Values.TrueForAll(x => x == 0)) monthly = SeriesDto.Empty;
            }

            var recent = role is Roles.Owner or Roles.Receptionist or Roles.Accountant
                ? (await bookings.SearchAsync(new(null, BookingView.All, null, null, null, 0, ListSize), cancellationToken)).Rows : [];
            var waiting = role is Roles.Owner or Roles.Receptionist or Roles.LabTechnician
                ? (await bookings.SearchAsync(new(null, BookingView.AwaitingSample, null, null, null, 0, ListSize), cancellationToken)).Rows : [];
            var toTest = role is Roles.Owner or Roles.LabTechnician or Roles.Pathologist
                ? (await orders.SearchAsync(null, OrderStages.Statuses["worklist"], true, null, null, 0, ListSize, cancellationToken)).Rows : [];
            var reports = role is Roles.Owner or Roles.Receptionist or Roles.LabTechnician or Roles.Pathologist
                ? (await orders.SearchAsync(null, OrderStages.Statuses["approved"], false, null, null, 0, ListSize, cancellationToken)).Rows : [];

            return ApiResponse<DashboardDto>.Success(new(
                counts.TotalPatients, counts.TodayPatients, counts.TodayBookings, counts.PendingSamples, counts.TestsInProgress,
                counts.PendingReports, counts.CompletedReports, todayRevenue,
                perDay.Count == 0 ? SeriesDto.Empty
                    : new([.. days.Select(d => Text(d, days.Count <= 7 ? "ddd" : "d MMM"))], [.. days.Select(d => (decimal)perDay.GetValueOrDefault(d))]),
                monthly,
                new([.. categories.Keys], [.. categories.Values.Select(x => (decimal)x)]),
                new([.. BookingStatuses.All], [.. BookingStatuses.All.Select(x => (decimal)statuses.GetValueOrDefault(x))]),
                [.. recent.Select(x => new DashboardRowDto(x.Code, Name(x), $"{Tests(x.Orders)}", Text(x.BookingDate, "d MMM"), x.Status, Tone(x.Status)))],
                [.. waiting.Select(x => new DashboardRowDto(x.Code, Name(x), Tests(x.Orders.FindAll(o => o.Status == OrderStatuses.AwaitingSample)),
                    x.IsHomeCollection ? "Home visit" : "Walk-in", OrderStatuses.AwaitingSample, "warning"))],
                [.. toTest.Select(x => new DashboardRowDto(x.Code, Name(x.Booking!), x.TestName, x.Priority, x.Status,
                    x.Priority == Priorities.Normal ? "info" : "danger"))],
                [.. reports.Select(x => new DashboardRowDto(x.ReportCode, Name(x.Booking!), x.TestName, Text(x.ApprovedOn!.Value.LabDay(), "d MMM"), x.Status, "success"))]));
        }

        private static string Name(Booking x) => PatientBriefDto.From(x.Patient!).Name;
        private static string Text(DateOnly date, string format) => date.ToString(format, CultureInfo.InvariantCulture);

        private static string Tests(List<TestOrder> orders)
        {
            var first = orders.MinBy(x => x.Sequence)?.TestName ?? "";
            return orders.Count > 1 ? $"{first} +{orders.Count - 1} more" : first;
        }

        private static string Tone(string status) => status switch
        {
            BookingStatuses.Completed => "success",
            BookingStatuses.InProgress => "primary",
            BookingStatuses.Cancelled => "danger",
            _ => "warning"
        };
    }

    // ---- Analytics ----
    public record GetRevenueReportQuery(DateOnly From, DateOnly To, bool ByMonth, int Skip = 0, int? Take = null) : IRequest<ApiResponse<ReportDto<RevenueRowDto>>>, IReportQuery;
    public record GetPatientReportQuery(DateOnly From, DateOnly To, bool ByMonth, int Skip = 0, int? Take = null) : IRequest<ApiResponse<ReportDto<PatientRowDto>>>, IReportQuery;
    public record GetTestReportQuery(DateOnly From, DateOnly To, int Skip = 0, int? Take = null) : IRequest<ApiResponse<ReportDto<TestRowDto>>>, IReportQuery;
    public record GetStockReportQuery(DateOnly From, DateOnly To, int Skip = 0, int? Take = null) : IRequest<ApiResponse<ReportDto<StockRowDto>>>, IReportQuery;
    public record GetReferralsQuery(DateOnly From, DateOnly To, int Skip = 0, int? Take = null) : IRequest<ApiResponse<ReportDto<ReferralRowDto>>>, IReportQuery;

    public class GetRevenueReportQueryValidator : ReportQueryValidator<GetRevenueReportQuery>;
    public class GetPatientReportQueryValidator : ReportQueryValidator<GetPatientReportQuery>;
    public class GetTestReportQueryValidator : ReportQueryValidator<GetTestReportQuery>;
    public class GetStockReportQueryValidator : ReportQueryValidator<GetStockReportQuery>;
    public class GetReferralsQueryValidator : ReportQueryValidator<GetReferralsQuery>;

    public class ReportQueryHandler(IInsightsRepository insights, ICurrentUserService currentUser, TimeProvider clock)
        : IRequestHandler<GetRevenueReportQuery, ApiResponse<ReportDto<RevenueRowDto>>>,
          IRequestHandler<GetPatientReportQuery, ApiResponse<ReportDto<PatientRowDto>>>,
          IRequestHandler<GetTestReportQuery, ApiResponse<ReportDto<TestRowDto>>>,
          IRequestHandler<GetStockReportQuery, ApiResponse<ReportDto<StockRowDto>>>,
          IRequestHandler<GetReferralsQuery, ApiResponse<ReportDto<ReferralRowDto>>>
    {
        public const int ExpiringDays = 30;

        // Naya period upar
        public async Task<ApiResponse<ReportDto<RevenueRowDto>>> Handle(GetRevenueReportQuery request, CancellationToken cancellationToken)
        {
            var billed = await insights.RevenuePerDayAsync(request.From, request.To, cancellationToken);
            var collected = await insights.CollectedPerDayAsync(request.From, request.To, cancellationToken);
            // Kisi din sirf purane bill ka paisa aaya ho to wo din bhi dikhna chahiye
            billed.AddRange(collected.Select(x => new RevenueRowDto(x.Key, 0, 0, 0, 0, x.Value, 0)));
            return Page(request, [.. billed.GroupBy(x => Period(x.Period, request.ByMonth)).OrderByDescending(x => x.Key).Select(x => Sum(x.Key, x))],
                rows => Sum(request.From, rows));

            static RevenueRowDto Sum(DateOnly period, IEnumerable<RevenueRowDto> rows) => rows.Aggregate(new RevenueRowDto(period, 0, 0, 0, 0, 0, 0),
                (a, x) => new(period, a.Bookings + x.Bookings, a.Gross + x.Gross, a.Discount + x.Discount, a.Net + x.Net, a.Collected + x.Collected, a.Due + x.Due));
        }

        public async Task<ApiResponse<ReportDto<PatientRowDto>>> Handle(GetPatientReportQuery request, CancellationToken cancellationToken) =>
            Page(request, [.. (await insights.VisitsPerDayAsync(request.From, request.To, cancellationToken))
                .GroupBy(x => Period(x.Period, request.ByMonth)).OrderByDescending(x => x.Key).Select(x => Sum(x.Key, x))],
                rows => Sum(request.From, rows));

        public async Task<ApiResponse<ReportDto<TestRowDto>>> Handle(GetTestReportQuery request, CancellationToken cancellationToken) =>
            Page(request, await insights.TestsAsync(request.From, request.To, cancellationToken),
                rows => new("", "", "", rows.Sum(x => x.Completed), rows.Sum(x => x.Pending), null));

        public async Task<ApiResponse<ReportDto<StockRowDto>>> Handle(GetStockReportQuery request, CancellationToken cancellationToken) =>
            Page(request, await insights.StockAsync(request.From, request.To, clock.Today().AddDays(ExpiringDays), cancellationToken),
                rows => new("", "", "", "", 0, 0, 0, 0, rows.Exists(x => x.Value is not null) ? rows.Sum(x => x.Value) : null, false, 0));

        public async Task<ApiResponse<ReportDto<ReferralRowDto>>> Handle(GetReferralsQuery request, CancellationToken cancellationToken)
        {
            var rows = await insights.ReferralsAsync(request.From, request.To, cancellationToken);
            if (currentUser.Role == Roles.Pathologist) rows = [.. rows.Select(x => x with { Revenue = null })];
            return Page(request, rows, all => new(Guid.Empty, "", null, all.Sum(x => x.Bookings),
                all.Exists(x => x.Revenue is not null) ? all.Sum(x => x.Revenue) : null, all.Max(x => x.LastBooking)));
        }

        private static PatientRowDto Sum(DateOnly period, IEnumerable<PatientRowDto> rows) => rows.Aggregate(new PatientRowDto(period, 0, 0, 0, 0),
            (a, x) => new(period, a.NewPatients + x.NewPatients, a.RepeatPatients + x.RepeatPatients, a.Visits + x.Visits, a.Referred + x.Referred));

        // Jod saari rows ka, rows sirf ek page ki
        private static ApiResponse<ReportDto<T>> Page<T>(IReportQuery request, List<T> rows, Func<List<T>, T> total) where T : class =>
            ApiResponse<ReportDto<T>>.Success(new(
                [.. rows.Skip(request.Skip).Take(request.Take ?? rows.Count)], rows.Count, rows.Count == 0 ? null : total(rows)));

        private static DateOnly Period(DateOnly day, bool byMonth) => byMonth ? new(day.Year, day.Month, 1) : day;
    }

    // ---- Ek mareez ki saari visits ----
    public record GetPatientHistoryQuery(Guid PatientId, int Skip = 0, int Take = 30) : IRequest<ApiResponse<PatientHistoryDto>>;

    public class GetPatientHistoryQueryValidator : AbstractValidator<GetPatientHistoryQuery>
    {
        public GetPatientHistoryQueryValidator()
        {
            RuleFor(x => x.Skip).GreaterThanOrEqualTo(0).WithMessage("Skip can't be negative");
            RuleFor(x => x.Take).InclusiveBetween(1, 100).WithMessage("Take must be from 1 to 100");
        }
    }

    public class GetPatientHistoryQueryHandler(IPatientRepository patients, IBookingRepository bookings)
        : IRequestHandler<GetPatientHistoryQuery, ApiResponse<PatientHistoryDto>>
    {
        public async Task<ApiResponse<PatientHistoryDto>> Handle(GetPatientHistoryQuery request, CancellationToken cancellationToken)
        {
            var patient = await patients.GetByIdAsync(request.PatientId, cancellationToken);
            if (patient is null) return ApiResponse<PatientHistoryDto>.Fail("Patient not found.", HttpStatusCode.NotFound);
            var (visits, total) = await bookings.GetByPatientAsync(patient.Id, request.Skip, request.Take, cancellationToken);
            // Paisa yahan nahi: technician aur pathologist bhi ye page dekhte hain
            return ApiResponse<PatientHistoryDto>.Success(new(PatientBriefDto.From(patient), [.. visits.Select(x => new VisitDto(
                x.Id, x.Code, x.BookingDate, x.Doctor?.Name, x.Status, x.Orders.Exists(o => o.Status == OrderStatuses.Approved),
                [.. x.Orders.OrderBy(o => o.Sequence).Select(o => new BookingTestDto(o.Id, o.Code, o.TestName, o.SampleType, o.Container, o.Status))]))], total));
        }
    }
}
