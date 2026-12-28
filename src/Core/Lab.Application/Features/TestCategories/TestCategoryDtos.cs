using Lab.Domain.Entities;

namespace Lab.Application.Features.TestCategories
{
    public record TestCategoryDto(Guid Id, string Code, string Name, string? Description, bool IsActive, int TestCount)
    {
        public static TestCategoryDto From(TestCategory x, int testCount) =>
            new(x.Id, x.Code, x.Name, x.Description, x.IsActive, testCount);
    }
}
