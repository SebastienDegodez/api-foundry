using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;

namespace Foundry.UnitTest.TeamContext;

/// <summary>A dictionary names its field and holds a value (teamcontext.md § Value objects). Port of TeamDictionaryTest.java.</summary>
public sealed class TeamDictionaryTests
{
    private static readonly DictionaryName Cities = new("cities.yaml");

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void ADictionaryWithoutFieldIsNotReadable(string? field)
    {
        var refusal = Assert.Throws<DictionaryNotReadableException>(() => new TeamDictionary(Cities, field, ["Paris"]));

        Assert.Equal(Cities, refusal.Name);
    }

    [Fact]
    public void ADictionaryWithoutValueIsNotReadable()
    {
        var refusal = Assert.Throws<DictionaryNotReadableException>(() => new TeamDictionary(Cities, "city", []));

        Assert.Equal(DictionaryNotReadableException.Reason, refusal.Message);
    }

    [Fact]
    public void ItsValuesDoNotChangeWithTheListItWasGiven()
    {
        var values = new List<string> { "Paris" };
        var cities = new TeamDictionary(Cities, "city", values);
        values.Add("Lyon");

        Assert.Equal(["Paris"], cities.Values);
    }

    [Fact]
    public void ItNamesItsFieldAsTheFileWritesIt() => Assert.Equal(" city ", new TeamDictionary(Cities, " city ", ["Paris"]).Field);
}
