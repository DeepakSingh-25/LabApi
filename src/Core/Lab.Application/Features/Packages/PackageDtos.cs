using Lab.Domain.Entities;

namespace Lab.Application.Features.Packages
{
    // Price = test ka aaj ka alag daam; package ki bachat page isi se nikaalta hai
    public record PackageTestDto(Guid Id, string Code, string Name, decimal Price, bool IsActive);

    public record PackageDto(
        Guid Id, string Code, string Name, decimal Price, int? ValidityDays, string? Description, bool IsActive,
        IReadOnlyList<PackageTestDto> Tests)
    {
        // Tests saath mein load hone chahiye
        public static PackageDto From(Package x) => new(
            x.Id, x.Code, x.Name, x.Price, x.ValidityDays, x.Description, x.IsActive,
            [.. x.Tests.OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase).ThenBy(t => t.Id)
                .Select(t => new PackageTestDto(t.Id, t.Code, t.Name, t.Price, t.IsActive))]);
    }
}
