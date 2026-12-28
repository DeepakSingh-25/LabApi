using Lab.Domain.Entities;

namespace Lab.Application.Features.TestParameters
{
    public record TestParameterDto(
        Guid Id, Guid TestId, string TestCode, string TestName, bool TestIsActive, string CategoryName, string Name, string? Unit,
        decimal? CriticalLow, decimal? CriticalHigh, bool IsActive, int RangeCount)
    {
        // Test (aur list mein uski Category) saath mein load honi chahiye
        public static TestParameterDto From(TestParameter x, int rangeCount) => new(
            x.Id, x.TestId, x.Test?.Code ?? "", x.Test?.Name ?? "", x.Test?.IsActive ?? true, x.Test?.Category?.Name ?? "", x.Name, x.Unit, x.CriticalLow, x.CriticalHigh, x.IsActive, rangeCount);
    }
}
