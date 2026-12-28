using FluentValidation;

namespace Lab.Application.Common.Validation
{
    // Lab ki value / limit: column decimal(12,4). Minus chalta hai (Base Excess), khaali bhi
    public static class LabValueRules
    {
        public const decimal Max = 99_999_999.9999m;

        public static IRuleBuilderOptions<T, decimal?> LabValue<T>(this IRuleBuilder<T, decimal?> rule, string label) =>
            rule.InclusiveBetween(-Max, Max).WithMessage($"{label} is too large")
                .Must(value => value is null || decimal.Round(value.Value, 4) == value)
                .WithMessage($"{label} can have at most 4 decimal places");
    }
}
