using Lab.Domain.Constants;
using Lab.Domain.Entities;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Lab.Application.Features.Laboratory
{
    // Result ka flag server lagata hai, browser nahi
    public static partial class ResultCalculator
    {
        // 4,50,000 ya 450,000 — par "13,5" number nahi maana jaata, warna 135 ban jaata
        [GeneratedRegex(@"^-?[0-9]{1,3}(,[0-9]{2,3})*,[0-9]{3}(\.[0-9]+)?\z")]
        private static partial Regex GroupedRegex();

        public static decimal? ToNumber(string value)
        {
            value = value.Trim();
            if (GroupedRegex().IsMatch(value)) value = value.Replace(",", "");
            return decimal.TryParse(value, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number)
                ? number : null;
        }

        public static ReferenceRange? RangeFor(IEnumerable<ReferenceRange> ranges, Guid parameterId, Patient patient, DateOnly on) =>
            ranges.FirstOrDefault(x => x.ParameterId == parameterId && x.Fits(patient.Gender, patient.DateOfBirth, on));

        // Null = number nahi, ya milane ke liye koi seema nahi
        public static string? Flag(string value, TestParameter parameter, ReferenceRange? range)
        {
            if (ToNumber(value) is not { } number) return null;
            var criticalLow = range?.CriticalLow ?? parameter.CriticalLow;
            var criticalHigh = range?.CriticalHigh ?? parameter.CriticalHigh;
            if (number < criticalLow) return ResultFlags.CriticalLow;
            if (number > criticalHigh) return ResultFlags.CriticalHigh;
            if (number < range?.MinValue) return ResultFlags.Low;
            if (number > range?.MaxValue) return ResultFlags.High;
            return range is null ? null : ResultFlags.Normal;
        }
    }
}
