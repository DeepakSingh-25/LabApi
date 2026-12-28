using Lab.Application.Features.TestParameters;
using Lab.Domain.Entities;

namespace Lab.Application.Features.ReferenceRanges
{
    public record ParameterRangesDto(TestParameterDto Parameter, List<ReferenceRangeDto> Ranges);

    public record ReferenceRangeDto(
        Guid Id, Guid ParameterId, string Gender, int AgeFrom, int? AgeTo, string AgeUnit,
        decimal? MinValue, decimal? MaxValue, decimal? CriticalLow, decimal? CriticalHigh)
    {
        public static ReferenceRangeDto From(ReferenceRange x) => new(
            x.Id, x.ParameterId, x.Gender, x.AgeFrom, x.AgeTo, x.AgeUnit,
            x.MinValue, x.MaxValue, x.CriticalLow, x.CriticalHigh);
    }
}
