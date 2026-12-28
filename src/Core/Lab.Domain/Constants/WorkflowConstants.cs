namespace Lab.Domain.Constants
{
    // In lists ka text web ke workflow.models.ts ke saath same hai

    public static class BookingStatuses
    {
        public const string Pending = "Pending";
        public const string InProgress = "In progress";
        public const string Completed = "Completed";
        public const string Cancelled = "Cancelled";
        public static readonly string[] All = [Pending, InProgress, Completed, Cancelled];
    }

    // Ek test ka safar, upar se neeche
    public static class OrderStatuses
    {
        public const string AwaitingSample = "Awaiting sample";
        public const string Collected = "Sample collected";
        public const string Ready = "Ready to test";
        public const string Draft = "Draft";
        public const string Submitted = "To verify";
        public const string Verified = "To approve";
        public const string Approved = "Approved";
        public const string Cancelled = "Cancelled";
    }

    public static class SampleStatuses
    {
        public const string Collected = "Collected";
        public const string Received = "Received";
        public const string Rejected = "Rejected";
        public static readonly string[] All = [Collected, Received, Rejected];
    }

    public static class Priorities
    {
        public const string Normal = "Normal";
        public const string Urgent = "Urgent";
        public const string Stat = "STAT";
        public static readonly string[] All = [Normal, Urgent, Stat];

        // Badi value = pehle karna hai
        public static int Rank(string priority) => Math.Max(0, Array.IndexOf(All, priority));
    }

    public static class PaymentMethods
    {
        public static readonly string[] All = ["Cash", "UPI", "Card", "Bank Transfer"];
    }

    public static class RejectionReasons
    {
        public static readonly string[] All =
            ["Hemolyzed", "Insufficient Quantity", "Clotted Sample", "Unlabeled / Mismatch", "Leaked Container", "Other"];
    }

    public static class ResultFlags
    {
        public const string Normal = "Normal";
        public const string Low = "Low";
        public const string High = "High";
        public const string CriticalLow = "Critical Low";
        public const string CriticalHigh = "Critical High";
        public static bool IsCritical(string? flag) => flag is CriticalLow or CriticalHigh;
    }

    public static class PageSizes
    {
        public static readonly string[] All = ["A4", "A5"];
    }
}

namespace Lab.Domain.Constants
{
    // Web ke inventory.models.ts ke saath same
    public static class InventoryCategories
    {
        public static readonly string[] All = ["Reagents", "Consumables", "Test Kits", "Equipment", "Other"];
    }

    public static class PurchaseStatuses
    {
        public const string Ordered = "Ordered";
        public const string PartlyReceived = "Partly received";
        public const string Received = "Received";
        public const string Cancelled = "Cancelled";
        public static readonly string[] All = [Ordered, PartlyReceived, Received, Cancelled];
    }

    public static class StockOutReasons
    {
        public static readonly string[] All = ["Used in lab", "Expired", "Damaged", "Returned to supplier", "Count correction"];
    }
}
