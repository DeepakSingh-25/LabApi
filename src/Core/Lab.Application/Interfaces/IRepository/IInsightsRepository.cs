using Lab.Application.Features.Insights;

namespace Lab.Application.Interfaces.IRepository
{
    public record DashboardCounts(
        int TotalPatients, int TodayPatients, int TodayBookings, int PendingSamples, int TestsInProgress, int PendingReports, int CompletedReports);

    // Sirf padhne wale jod-ghataav. Cancel hui bookings kahin nahi gini jaati (status chart chhodkar)
    public interface IInsightsRepository
    {
        Task<DashboardCounts> CountAsync(DateOnly today, CancellationToken cancellationToken = default);
        Task<Dictionary<DateOnly, int>> PatientsPerDayAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
        // Jama minus refund, din ke hisaab se
        Task<Dictionary<DateOnly, decimal>> CollectedPerDayAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
        Task<Dictionary<string, int>> BookingStatusesAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
        Task<Dictionary<string, int>> TestCategoriesAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);

        // Collected abhi 0; handler payment ki tareekh se bharta hai
        Task<List<RevenueRowDto>> RevenuePerDayAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
        Task<List<PatientRowDto>> VisitsPerDayAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
        Task<List<TestRowDto>> TestsAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
        Task<List<StockRowDto>> StockAsync(DateOnly from, DateOnly to, DateOnly expiringBefore, CancellationToken cancellationToken = default);
        Task<List<ReferralRowDto>> ReferralsAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
    }
}
