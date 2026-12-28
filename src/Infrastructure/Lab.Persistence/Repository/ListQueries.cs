using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace Lab.Persistence.Repository
{
    // Har list ki paging aur search ka saanjha kaam
    internal static partial class ListQueries
    {
        [GeneratedRegex(@"[\s()+-]")]
        private static partial Regex PhoneMarksRegex();

        // Query pehle se sorted honi chahiye, warna page badalne par rows dohra sakti hain
        public static async Task<(List<T> Rows, int Total)> PageAsync<T>(
            this IQueryable<T> query, int skip, int take, CancellationToken cancellationToken)
        {
            var total = await query.CountAsync(cancellationToken);
            return (total <= skip ? [] : await query.Skip(skip).Take(take).ToListAsync(cancellationToken), total);
        }

        // Khaali search = koi filter nahi
        public static string? Term(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

        // "+91 98765 00001" bhi wahi mobile hai; number na ho to text waisa hi
        public static string Phone(string term)
        {
            var digits = PhoneMarksRegex().Replace(term, "");
            if (digits.Length == 0 || !digits.All(char.IsAsciiDigit)) return term;
            return digits.Length > 10 ? digits[^10..] : digits;
        }
    }
}
