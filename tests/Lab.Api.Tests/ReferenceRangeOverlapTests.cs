using Lab.Domain.Entities;

namespace Lab.Api.Tests;

public class ReferenceRangeOverlapTests
{
    [Theory]
    // Gender
    [InlineData("Male", 18, null, "Years", "Female", 18, null, "Years", false)]
    [InlineData("All", 18, null, "Years", "Female", 18, null, "Years", true)]
    [InlineData("All", 0, 12, "Years", "Male", 13, null, "Years", false)]
    // Dono umar shaamil hain
    [InlineData("All", 0, 12, "Years", "All", 12, 18, "Years", true)]
    [InlineData("All", 0, 5, "Days", "All", 6, 28, "Days", false)]
    [InlineData("All", 5, 5, "Years", "All", 0, null, "Years", true)]
    // Alag unit
    [InlineData("All", 0, 11, "Months", "All", 1, 12, "Years", false)]
    [InlineData("All", 0, 12, "Months", "All", 1, 12, "Years", true)]
    [InlineData("All", 0, 28, "Days", "All", 1, 11, "Months", false)]
    [InlineData("All", 0, 30, "Days", "All", 1, 11, "Months", false)]
    [InlineData("All", 0, 60, "Days", "All", 1, 11, "Months", true)]
    [InlineData("All", 0, null, "Days", "All", 1, null, "Years", true)]
    public void Overlaps_IsTheSameBothWays(
        string genderA, int fromA, int? toA, string unitA, string genderB, int fromB, int? toB, string unitB, bool expected)
    {
        var a = new ReferenceRange { Gender = genderA, AgeFrom = fromA, AgeTo = toA, AgeUnit = unitA };
        var b = new ReferenceRange { Gender = genderB, AgeFrom = fromB, AgeTo = toB, AgeUnit = unitB };
        Assert.Equal(expected, a.Overlaps(b));
        Assert.Equal(expected, b.Overlaps(a));
    }

    [Theory]
    [InlineData("All", 0, null, "Years", "Everyone, all ages")]
    [InlineData("Male", 18, null, "Years", "Male, 18 years and above")]
    [InlineData("Female", 0, 28, "Days", "Female, 0 to 28 days")]
    public void Describe_ReadsLikeASentence(string gender, int from, int? to, string unit, string expected) =>
        Assert.Equal(expected, new ReferenceRange { Gender = gender, AgeFrom = from, AgeTo = to, AgeUnit = unit }.Describe());
}
