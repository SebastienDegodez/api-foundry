using Foundry.Domain.Design;

namespace Foundry.UnitTest.Design;

/// <summary>Technique codes the entry point receives, and the algorithm each runs. Port of TechniqueTest.java.</summary>
public sealed class TechniqueTests
{
    [Fact]
    public void FindsATechniqueByItsCode() =>
        Assert.Equal(Technique.EquivalencePartitions, Technique.WithText("equivalence-partitions"));

    [Fact]
    public void RefusesAnUnknownCodeNamingIt() =>
        Assert.Equal("random", Assert.Throws<TechniqueNotSupportedException>(() => Technique.WithText("random")).Technique);

    [Fact]
    public void NoCodeSelectsTheGherkinTechnique()
    {
        Assert.Equal("gherkin", Assert.Throws<TechniqueNotSupportedException>(() => Technique.WithText("gherkin")).Technique);
        Assert.Equal("gherkin", Technique.Gherkin.Text);
    }

    [Fact]
    public void NoCodeSelectsTheTrafficTechnique()
    {
        Assert.Equal("traffic", Assert.Throws<TechniqueNotSupportedException>(() => Technique.WithText("traffic")).Technique);
        Assert.Equal("traffic", Technique.Traffic.Text);
    }
}
