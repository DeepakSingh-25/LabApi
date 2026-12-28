using Lab.Domain.Entities;
using Lab.Persistence.Context;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Lab.Persistence.Repository
{
    // Bookings, samples, orders, reports, payments — sab pages par ek hi search: number, mareez ka naam ya mobile
    internal static partial class BookingSearch
    {
        // BK-1001, INV 1001, ORD-1001-2, SMP-1001-1, RPT-1001-1, RCP-1001-1
        [GeneratedRegex(@"^(BK|INV|ORD|SMP|RPT|RCP|RFD)[\s-]*([0-9]{1,9})(-[0-9]{1,4})?\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex CodeRegex();

        [GeneratedRegex(@"^PAT[\s-]*([0-9]{1,9})\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex PatientCodeRegex();

        [GeneratedRegex(@"[\s()+-]")]
        private static partial Regex PhoneMarksRegex();

        [GeneratedRegex(@"^[0-9]+\z")]
        private static partial Regex DigitsRegex();

        public static IQueryable<Booking> Matching(this ApplicationDbContext context, string? text) => Matching(context.Bookings, text);

        public static IQueryable<Booking> Matching(IQueryable<Booking> query, string? text)
        {
            text = text?.Trim();
            if (string.IsNullOrEmpty(text)) return query;

            if (CodeRegex().Match(text) is { Success: true } code)
            {
                var number = Number(code.Groups[2].Value);
                return query.Where(x => x.Number == number);
            }
            if (PatientCodeRegex().Match(text) is { Success: true } patient)
            {
                var number = Number(patient.Groups[1].Value);
                return query.Where(x => x.Patient!.Number == number);
            }

            var digits = PhoneMarksRegex().Replace(text, "");
            if (DigitsRegex().IsMatch(digits))
            {
                int? number = int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : null;
                if (digits.Length > 10) digits = digits[^10..];
                return query.Where(x => x.Number == number || x.Patient!.MobileNo.Contains(digits));
            }

            foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(5))
                query = query.Where(x => x.Patient!.FirstName.Contains(word) || x.Patient.LastName!.Contains(word) || x.Patient.MobileNo.Contains(word));
            return query;
        }

        private static int Number(string digits) => int.Parse(digits, CultureInfo.InvariantCulture);
    }
}
