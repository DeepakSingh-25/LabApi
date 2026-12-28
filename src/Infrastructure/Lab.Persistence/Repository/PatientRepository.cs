using Lab.Application.Interfaces.IRepository;
using Lab.Domain.Entities;
using Lab.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Lab.Persistence.Repository
{
    public partial class PatientRepository(ApplicationDbContext context) : Repository<Patient>(context), IPatientRepository
    {
        private const int FirstNumber = 1001;

        [GeneratedRegex(@"[\s()+-]")]
        private static partial Regex PhoneMarksRegex();

        [GeneratedRegex(@"^[0-9]+\z")]
        private static partial Regex DigitsRegex();

        [GeneratedRegex(@"^PAT[\s-]*([0-9]{1,9})\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex CodeRegex();

        public async Task<(List<Patient> Rows, int Total)> SearchAsync(
            string? text, bool? isActive, int skip, int take, CancellationToken cancellationToken = default)
        {
            var query = Matching(Set.AsNoTracking(), text);
            if (isActive is { } active) query = query.Where(x => x.IsActive == active);

            var total = await query.CountAsync(cancellationToken);
            var rows = await query.OrderByDescending(x => x.Number).Skip(skip).Take(take).ToListAsync(cancellationToken);
            return (rows, total);
        }

        public Task<Patient?> FindSameAsync(
            string firstName, string? lastName, string mobileNo, Guid? excludeId, CancellationToken cancellationToken = default) =>
            Set.AsNoTracking().FirstOrDefaultAsync(
                x => x.MobileNo == mobileNo && x.FirstName == firstName && x.LastName == lastName && x.Id != excludeId, cancellationToken);

        public async Task<int> NextNumberAsync(CancellationToken cancellationToken = default) =>
            (await Set.IgnoreQueryFilters([ApplicationDbContext.SoftDeleteFilter]).MaxAsync(x => (int?)x.Number, cancellationToken)
                ?? FirstNumber - 1) + 1;

        private static IQueryable<Patient> Matching(IQueryable<Patient> query, string? text)
        {
            text = text?.Trim();
            if (string.IsNullOrEmpty(text)) return query;

            if (CodeRegex().Match(text) is { Success: true } code)
            {
                var number = int.Parse(code.Groups[1].Value, CultureInfo.InvariantCulture);
                return query.Where(x => x.Number == number);
            }

            // "+91 98765 00001" aur "098765-00001" bhi wahi mobile hai
            var digits = PhoneMarksRegex().Replace(text, "");
            if (DigitsRegex().IsMatch(digits))
            {
                int? number = int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : null;
                if (digits.Length > 10) digits = digits[^10..];
                return query.Where(x => x.MobileNo.Contains(digits) || x.Number == number);
            }

            // Har shabd kahin na kahin milna chahiye: "rao meera", "meera 98765"
            foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(5))
                query = query.Where(x =>
                    x.FirstName.Contains(word) || x.LastName!.Contains(word) || x.MobileNo.Contains(word));
            return query;
        }
    }
}
