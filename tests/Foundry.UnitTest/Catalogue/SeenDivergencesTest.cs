using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Catalogue;

/// <summary>EP-001-S21: the divergences no team accepted of an API, compared as values, as the store reads them back.</summary>
public sealed class SeenDivergencesTest
{
    private static readonly DateTimeOffset At = new(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void The_same_divergences_in_the_same_order_are_the_same()
    {
        Assert.Equal(SeenDivergences.Of([Seen("status", At)]), SeenDivergences.Of([Seen("status", At)]));
        Assert.Equal(SeenDivergences.Of([Seen("status", At)]).GetHashCode(), SeenDivergences.Of([Seen("status", At)]).GetHashCode());
        Assert.True(SeenDivergences.Of([Seen("status", At)]).Equals((object)SeenDivergences.Of([Seen("status", At)])));
    }

    [Fact]
    public void Other_divergences_another_hour_or_none_are_not_the_same()
    {
        var seen = SeenDivergences.Of([Seen("status", At)]);

        Assert.NotEqual(SeenDivergences.Of([Seen("eta", At)]), seen);
        Assert.NotEqual(SeenDivergences.Of([Seen("status", At.AddHours(1))]), seen);
        Assert.NotEqual(SeenDivergences.None, seen);
        Assert.False(seen.Equals(null));
        Assert.False(seen.Equals((object)"status"));
    }

    private static SeenDivergence Seen(string field, DateTimeOffset at) =>
        new(new DivergenceSighting(new OperationKey("GET /orders/{id}"), new DivergenceFinding("value-outside-enum", new DivergenceSite("200", field))), at);
}
