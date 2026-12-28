using Lab.Application.Features.Bookings;

namespace Lab.Application.Features.Insights
{
    // Shape web ke lims.models.ts DashboardSummary ke saath same
    public record SeriesDto(List<string> Labels, List<decimal> Values)
    {
        public static SeriesDto Empty => new([], []);
    }

    public record DashboardRowDto(string Id, string Primary, string Secondary, string Meta, string Status, string Tone);

    public record DashboardDto(
        int TotalPatients, int TodayPatients, int TodayBookings, int PendingSamples, int TestsInProgress, int PendingReports,
        int CompletedReports, decimal? TodayRevenue, SeriesDto DailyPatients, SeriesDto MonthlyRevenue, SeriesDto TestCategoryDistribution,
        SeriesDto BookingStatusDistribution, List<DashboardRowDto> RecentBookings, List<DashboardRowDto> PendingSampleCollections,
        List<DashboardRowDto> PendingTestResults, List<DashboardRowDto> RecentReports);

    // Total: poori list ka jod, sirf is page ka nahi. Khaali list par null
    public record ReportDto<T>(List<T> Data, int TotalCount, T? Total) where T : class;

    // Period = din, ya mahine ki pehli tareekh
    public record RevenueRowDto(
        DateOnly Period, int Bookings, decimal Gross, decimal Discount, decimal Net, decimal Collected, decimal Due);

    public record PatientRowDto(DateOnly Period, int NewPatients, int RepeatPatients, int Visits, int Referred);

    public record TestRowDto(string Code, string Name, string Category, int Completed, int Pending, double? AverageHours);

    public record StockRowDto(
        string Code, string Name, string Category, string Unit, decimal Opening, decimal In, decimal Out, decimal Closing,
        decimal? Value, bool IsLow, int Expiring);

    // Revenue null = is role ko paisa nahi dikhta
    public record ReferralRowDto(Guid DoctorId, string DoctorName, string? Hospital, int Bookings, decimal? Revenue, DateOnly LastBooking);

    public record VisitDto(
        Guid BookingId, string BookingCode, DateOnly BookingDate, string? DoctorName, string Status, bool HasReport, List<BookingTestDto> Tests);
    public record PatientHistoryDto(PatientBriefDto Patient, List<VisitDto> Visits, int TotalCount);
}
