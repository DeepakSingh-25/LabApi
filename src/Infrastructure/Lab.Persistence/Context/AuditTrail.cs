using Lab.Application.Interfaces.IService;
using Lab.Domain.Common;
using Lab.Domain.Constants;
using Lab.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Lab.Persistence.Context
{
    // Har save ke saath likhta hai ki kisne kya badla. Handler ko kuch nahi karna padta, isliye koi badlav chhoot nahi sakta
    internal static partial class AuditTrail
    {
        // Inki purani aur nayi value bhi likhi jaati hai; baaki ka sirf naam (pata, bimari, mobile log mein nahi)
        private static readonly HashSet<string> WithValues =
        [
            "Status", "Priority", "Price", "DiscountAmount", "NetAmount", "PaidAmount", "BookingDate", "IsActive", "Role", "Attempt",
            "ReportVersion", "TaxPercent", "MinValue", "MaxValue", "CriticalLow", "CriticalHigh", "MinStock", "Value", "Name", "Code",
            "RequireApproval", "EmailBooking", "EmailReport", "EmailCritical"
        ];

        private static readonly HashSet<string> Ignored =
        [
            "CreatedOn", "CreatedBy", "ModifiedOn", "ModifiedBy", "IsDeleted", "CompanyId", "OrderSequence", "PriorityRank", "TestNames",
            "LastLoginOn", "FailedLoginCount", "LockoutEnd", "PasswordHash", "PasswordChangedOn", "EmailVerified", "OnboardingCompleted"
        ];

        [GeneratedRegex("(?<=[a-z])(?=[A-Z])")]
        private static partial Regex WordStart();

        public static void Write(ChangeTracker tracker, ICurrentUserService user)
        {
            foreach (var entry in tracker.Entries<AuditLog>().ToList())
            {
                if (entry.State is EntityState.Modified or EntityState.Deleted)
                    throw new InvalidOperationException("The audit log cannot be changed.");
                // Pichhla save fail hua tha (number takraya); wahi badlav neeche dobara likha jaayega
                if (entry.State == EntityState.Added) entry.State = EntityState.Detached;
            }

            // Signup jaise kaam mein lab abhi login nahi hai
            if (user.CompanyId is not { } companyId) return;

            var rows = new List<AuditLog>();
            foreach (var entry in tracker.Entries().Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted))
            {
                if (Describe(entry.Entity) is not var (module, record)) continue;
                var deleted = entry.State == EntityState.Deleted ||
                    entry is { State: EntityState.Modified, Entity: BaseEntity { IsDeleted: true } };
                var action = deleted ? "Deleted" : entry.State == EntityState.Added ? "Added" : "Updated";
                string? details = null;
                if (action == "Updated")
                {
                    details = Changes(entry);
                    // Sirf login ka samay jaisi cheez badli
                    if (details.Length == 0) continue;
                }
                rows.Add(new AuditLog
                {
                    CompanyId = companyId, At = DateTime.UtcNow, UserName = user.Email ?? "", Role = user.Role ?? "",
                    Module = module, Action = action, Record = Cut(record, 200), Details = details is null ? null : Cut(details, 1000)
                });
            }
            tracker.Context.AddRange(rows);
        }

        private static (string Module, string Record)? Describe(object entity) => entity switch
        {
            TestCategory x => ("Test categories", x.Name),
            LabTest x => ("Tests", x.Name),
            TestParameter x => ("Test parameters", x.Name),
            ReferenceRange x => ("Reference ranges", x.Describe()),
            Doctor x => ("Doctors", $"Dr. {x.Name}"),
            Patient x => ("Patients", x.Code),
            Package x => ("Packages", x.Name),
            Booking x => ("Bookings", x.Code),
            Payment x => (x.IsRefund ? "Refunds" : "Payments", x.Code),
            Sample x => ("Samples", x.Code),
            TestOrder x => ("Laboratory", $"{x.Code} {x.TestName}"),
            // Pehli baar likha result order ke badlav mein aa jaata hai; yahan sirf baad mein badli value
            TestResult x => ("Results", x.Name),
            Retest x => ("Retests", x.Reason),
            LabSettings => ("Settings", "Lab settings"),
            Company x => ("Settings", x.TradeName ?? x.LegalName),
            ReportTemplate x => ("Report templates", x.Name),
            InventoryItem x => ("Inventory items", x.Name),
            Supplier x => ("Suppliers", x.Name),
            // Quantity ka badlav StockMovement mein likha hota hai
            StockMovement x => ("Stock", $"{x.Item?.Name ?? x.Batch?.Item?.Name} {(x.IsOut ? "out" : "in")}: {x.Quantity:0.##}".TrimStart()),
            PurchaseOrder x => ("Purchase orders", x.Code),
            User x => ("Staff", x.FullName),
            _ => null
        };

        private static string Changes(EntityEntry entry)
        {
            var changes = entry.Properties
                .Where(p => p.IsModified && !Ignored.Contains(p.Metadata.Name) && !Equals(p.OriginalValue, p.CurrentValue))
                .Select(p =>
                {
                    var name = Words(p.Metadata.Name);
                    return WithValues.Contains(p.Metadata.Name) ? $"{name}: {Text(p.OriginalValue)} → {Text(p.CurrentValue)}" : $"{name} changed";
                });
            return string.Join("; ", changes);
        }

        private static string Words(string name)
        {
            if (name.EndsWith("Id", StringComparison.Ordinal)) name = name[..^2];
            var words = WordStart().Replace(name, " ").ToLowerInvariant();
            return char.ToUpperInvariant(words[0]) + words[1..];
        }

        private static string Text(object? value) => value switch
        {
            null or "" => "blank",
            true => "yes",
            false => "no",
            decimal d => d.ToString("0.##", CultureInfo.InvariantCulture),
            DateOnly d => d.ToString("d MMM yyyy", CultureInfo.InvariantCulture),
            _ => Convert.ToString(value, CultureInfo.InvariantCulture)!
        };

        private static string Cut(string text, int max) => text.Length <= max ? text : text[..max];
    }
}
