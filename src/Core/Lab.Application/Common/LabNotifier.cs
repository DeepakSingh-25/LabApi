using Lab.Application.Interfaces.IRepository;
using Lab.Application.Interfaces.IService;
using Lab.Domain.Constants;
using Lab.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Lab.Application.Common
{
    // Settings > Notifications wale email. Email na jaaye to bhi asli kaam (booking, report) ho chuka hota hai, isliye sirf log.
    // Test ka naam ya result email mein nahi likha jaata
    public class LabNotifier(
        ISettingsRepository settings, ICompanyRepository companies, IUserRepository users,
        ICurrentUserService currentUser, IEmailSender email, ILogger<LabNotifier> logger)
    {
        public async Task BookingMadeAsync(Booking booking, CancellationToken cancellationToken)
        {
            if (booking.Patient?.Email is not { } to || !(await settings.GetAsync(cancellationToken)).EmailBooking) return;
            var lab = await LabNameAsync(cancellationToken);
            await SendAsync(to, $"{lab}: booking {booking.Code}",
                $"Your booking {booking.Code} at {lab} is confirmed for {booking.BookingDate:d MMM yyyy}. Amount: Rs {booking.NetAmount:0.##}.");
        }

        public async Task ReportsReadyAsync(Booking booking, CancellationToken cancellationToken)
        {
            if (booking.Status != BookingStatuses.Completed || booking.Patient?.Email is not { } to
                || !(await settings.GetAsync(cancellationToken)).EmailReport) return;
            var lab = await LabNameAsync(cancellationToken);
            await SendAsync(to, $"{lab}: report ready for {booking.Code}",
                $"The report for your booking {booking.Code} is ready. Please collect it from {lab}.");
        }

        public async Task CriticalResultAsync(TestOrder order, CancellationToken cancellationToken)
        {
            if (!(await settings.GetAsync(cancellationToken)).EmailCritical || currentUser.CompanyId is not { } companyId) return;
            foreach (var user in await users.GetByCompanyAsync(companyId, cancellationToken))
            {
                if (user is { IsActive: true, EmailVerified: true, Role: Roles.Owner or Roles.Pathologist })
                    await SendAsync(user.Email, $"Critical result waiting: {order.Code}",
                        $"A critical result was entered for {order.Code}. Please verify it in LabFlow now.");
            }
        }

        private async Task<string> LabNameAsync(CancellationToken cancellationToken) =>
            await companies.GetByIdAsync(currentUser.CompanyId!.Value, cancellationToken) is { } lab ? lab.TradeName ?? lab.LegalName : "your lab";

        private async Task SendAsync(string to, string subject, string body)
        {
            try
            {
                await email.SendAsync(to, subject, body, CancellationToken.None);
            }
            catch (Exception ex)
            {
                logger.LogError("Notification email failed: {ErrorType}", ex.GetType().Name);
            }
        }
    }
}
