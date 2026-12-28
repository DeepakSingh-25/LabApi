using Lab.Domain.Entities;

namespace Lab.Application.Features.LabTests
{
    public record LabTestDto(
        Guid Id, string Code, string Name, Guid CategoryId, string CategoryName,
        string SampleType, string? Container, decimal Price, int? TurnaroundHours, string? Preparation, bool IsActive, int ParameterCount)
    {
        // Category saath mein load honi chahiye
        public static LabTestDto From(LabTest x, int parameterCount) => new(
            x.Id, x.Code, x.Name, x.CategoryId, x.Category?.Name ?? "",
            x.SampleType, x.Container, x.Price, x.TurnaroundHours, x.Preparation, x.IsActive, parameterCount);
    }
}
