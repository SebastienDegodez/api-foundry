using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>A dictionary names its field and holds a value (teamcontext.md § Value objects).</summary>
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

    // Test passwords a team keeps are flagged to the agent that reads them, never refused (EP-002-S05).
    [Theory]
    [InlineData("password", true)]
    [InlineData("user.pwd", true)]
    [InlineData("currency", false)]
    public void ItTellsWhetherItsFieldNamesACredential(string field, bool credential) =>
        Assert.Equal(credential, new TeamDictionary(Cities, field, ["x"]).NamesCredential());

    // A credential dictionary is flagged to the agent with its field, its values left out (NFR-04).
    [Fact]
    public void ItDisclosesNoValueOfAFieldThatNamesACredential() =>
        Assert.Empty(new TeamDictionary(Cities, "password", ["essai-1"]).DisclosedValues());

    [Fact]
    public void ItDisclosesEachValueOfAnyOtherField() =>
        Assert.Equal(["Paris", "Lyon"], new TeamDictionary(Cities, "city", ["Paris", "Lyon"]).DisclosedValues());
}
