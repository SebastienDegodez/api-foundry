using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>A path parameter's values are drawn again once per design, however many examples look for one (PRD §5).</summary>
public sealed class TakenValuesTests
{
    [Fact]
    public void AValueIsDrawnOnceAndOnlyWhenAskedFor()
    {
        var drawn = 0;
        var draws = Enumerable.Range(1, 3).Select(number =>
        {
            drawn++;
            return new ResolvedValue(new ExampleValue(number.ToString(System.Globalization.CultureInfo.InvariantCulture)), ValueOrigin.Contract());
        });
        var taken = new TakenValues();

        Assert.Equal(["1", "2"], Texts(taken.DrawnAgain(draws).Take(2)));
        Assert.Equal(2, drawn);
        Assert.Equal(["1", "2", "3"], Texts(taken.DrawnAgain(draws)));
        Assert.Equal(["1", "2", "3"], Texts(taken.DrawnAgain(draws)));
        Assert.Equal(3, drawn);
    }

    private static List<string> Texts(IEnumerable<ResolvedValue> values) => [.. values.Select(value => value.Value.Json)];
}
