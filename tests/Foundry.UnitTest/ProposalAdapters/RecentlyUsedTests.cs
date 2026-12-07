using Foundry.Infrastructure.Checks;

namespace Foundry.UnitTest.ProposalAdapters;

/// <summary>The last contracts read are kept, the least recently used one leaving first (E5.5: a keystroke does not read the contract again).</summary>
public sealed class RecentlyUsedTests
{
    private readonly List<string> built = [];

    [Fact]
    public void AKeptValueIsNotBuiltAgain()
    {
        var kept = new RecentlyUsed<string>(2);

        var first = kept.Get("a", Build);
        var again = kept.Get("a", Build);

        Assert.Same(first, again);
        Assert.Equal(["a"], built);
    }

    [Fact]
    public void TheLeastRecentlyUsedValueLeavesFirst()
    {
        var kept = new RecentlyUsed<string>(2);
        kept.Get("a", Build);
        kept.Get("b", Build);
        kept.Get("a", Build);

        kept.Get("c", Build);
        kept.Get("a", Build);
        kept.Get("b", Build);

        Assert.Equal(["a", "b", "c", "b"], built);
    }

    [Fact]
    public void ATextIsKeptUnderItsDigest()
    {
        var kept = new RecentlyUsed<string>(2);

        kept.Get(new string('x', 1000), Build);

        Assert.Equal(64, Assert.Single(kept.Keys()).Length);
    }

    private string Build(string key)
    {
        built.Add(key.Length > 10 ? "long" : key);
        return new string(key.ToCharArray());
    }
}
