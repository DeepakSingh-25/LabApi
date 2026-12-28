namespace Lab.Application.Common
{
    // Lab India mein hai: "aaj" raat 12 baje IST par badalta hai, UTC par nahi
    public static class LabClock
    {
        private static readonly TimeSpan India = new(5, 30, 0);

        public static DateOnly Today(this TimeProvider clock) => DateOnly.FromDateTime(clock.GetUtcNow().ToOffset(India).DateTime);

        public static DateTime UtcNow(this TimeProvider clock) => clock.GetUtcNow().UtcDateTime;

        // Us din ki shuruaat, UTC mein — database ke samay se milane ke liye
        public static DateTime StartUtc(this DateOnly day) => day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) - India;

        public static DateOnly LabDay(this DateTime utc) => DateOnly.FromDateTime(utc + India);

        // Database se Kind nahi aata; iske bina browser ise local samay samajh leta
        public static DateTime AsUtc(this DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);
        public static DateTime? AsUtc(this DateTime? value) => value?.AsUtc();
    }
}
