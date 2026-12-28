using Lab.Domain.Common;
using Lab.Domain.Constants;

namespace Lab.Domain.Entities
{
    // Parameter ki normal range: Hemoglobin, Male, 18 saal se upar -> 13 se 17
    public class ReferenceRange : BaseEntity, ICompanyOwned
    {
        public Guid CompanyId { get; set; }
        public Company? Company { get; set; }
        public Guid ParameterId { get; set; }
        public TestParameter? Parameter { get; set; }
        // Genders.Values mein se ek
        public string Gender { get; set; } = Genders.All;
        // Poori ho chuki umar, dono taraf shaamil: 1 se 12 Years = 13va janamdin aane tak. AgeTo null = koi upari seema nahi
        public int AgeFrom { get; set; }
        public int? AgeTo { get; set; }
        public string AgeUnit { get; set; } = AgeUnits.Years;
        // Kam se kam ek zaroori. Sirf Max = "200 tak", sirf Min = "40 ya zyada"
        public decimal? MinValue { get; set; }
        public decimal? MaxValue { get; set; }
        // Null = parameter wali critical limit chalegi
        public decimal? CriticalLow { get; set; }
        public decimal? CriticalHigh { get; set; }

        // Kya koi mareez dono range mein aa sakta hai? Ek mareez ki ek hi range honi chahiye
        public bool Overlaps(ReferenceRange other)
        {
            if (Gender != other.Gender && Gender != Genders.All && other.Gender != Genders.All)
                return false;

            if (AgeUnit == other.AgeUnit)
                return AgeFrom <= (other.AgeTo ?? int.MaxValue) && other.AgeFrom <= (AgeTo ?? int.MaxValue);

            // Mahina 28 se 31 din ka hota hai, isliye "0 se 30 Days" ke baad "1 Month" se shuru karna sahi hai
            var sharedDays = Math.Min(EndDay, other.EndDay) - Math.Max(StartDay, other.StartDay);
            return sharedDays > 1;
        }

        // Kya ye range is mareez par lagti hai? "Other" gender par sirf All wali range
        public bool Fits(string gender, DateOnly dateOfBirth, DateOnly on)
        {
            if (Gender != Genders.All && Gender != gender) return false;
            var months = (on.Year - dateOfBirth.Year) * 12 + on.Month - dateOfBirth.Month - (on.Day < dateOfBirth.Day ? 1 : 0);
            var age = AgeUnit switch
            {
                "Days" => on.DayNumber - dateOfBirth.DayNumber,
                "Months" => months,
                _ => months / 12
            };
            return age >= AgeFrom && age <= (AgeTo ?? int.MaxValue);
        }

        // Report par: "13 - 17", "Up to 200", "40 or more"
        public string RangeText => (MinValue, MaxValue) switch
        {
            ({ } min, { } max) => $"{Plain(min)} - {Plain(max)}",
            (null, { } max) => $"Up to {Plain(max)}",
            ({ } min, null) => $"{Plain(min)} or more",
            _ => ""
        };

        private static string Plain(decimal value) => value.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture);

        // Message mein dikhane ke liye: "Male, 18 years and above"
        public string Describe()
        {
            var who = Gender == Genders.All ? "Everyone" : Gender;
            var unit = AgeUnit.ToLowerInvariant();
            if (AgeTo is null)
                return AgeFrom == 0 ? $"{who}, all ages" : $"{who}, {AgeFrom} {unit} and above";
            return $"{who}, {AgeFrom} to {AgeTo} {unit}";
        }

        private double StartDay => AgeFrom * AgeUnits.Days(AgeUnit);
        private double EndDay => AgeTo is { } to ? (to + 1) * AgeUnits.Days(AgeUnit) : double.MaxValue;
    }
}
