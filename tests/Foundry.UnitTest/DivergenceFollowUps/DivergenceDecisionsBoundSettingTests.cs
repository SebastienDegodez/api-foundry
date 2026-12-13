using Foundry.Application.Design;
using Foundry.Infrastructure.Design;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Primitives;

namespace Foundry.UnitTest.DivergenceFollowUps;

/// <summary>The host's divergence decisions bound, read from its settings when it starts.</summary>
public sealed class DivergenceDecisionsBoundSettingTests
{
    [Fact]
    public void AHostThatSetsNoBoundKeepsTenThousand() =>
        Assert.Equal(DivergenceDecisionsBound.Standard, TrafficDesignServices.DivergenceDecisionsBoundOf(Settings([])).Most);

    [Theory]
    [InlineData("foundry:divergences:most-decisions")]
    [InlineData("FOUNDRY_DIVERGENCES_MOST_DECISIONS")]
    public void TheSettingOrItsVariableSetsTheBound(string key) =>
        Assert.Equal(10, TrafficDesignServices.DivergenceDecisionsBoundOf(Settings(new() { [key] = " 10 " })).Most);

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("ten")]
    [InlineData("1.5")]
    public void AWrongBoundStopsTheHostNamingTheSetting(string written)
    {
        var refused = Assert.Throws<InvalidOperationException>(
            () => TrafficDesignServices.DivergenceDecisionsBoundOf(Settings(new() { ["FOUNDRY_DIVERGENCES_MOST_DECISIONS"] = written })));

        Assert.Equal($"foundry.divergences.most-decisions must be a whole number of 1 or more, not \"{written}\"", refused.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ABoundBelowOneIsRefused(int most) =>
        Assert.Equal("most", Assert.Throws<ArgumentOutOfRangeException>(() => new DivergenceDecisionsBound(most)).ParamName);

    private static Written Settings(Dictionary<string, string?> values) => new(values);

    /// <summary>Settings as written, read by key only: all the host reads of them.</summary>
    private sealed class Written(Dictionary<string, string?> values) : IConfiguration
    {
        public string? this[string key]
        {
            get => values.GetValueOrDefault(key);
            set => values[key] = value;
        }

        public IEnumerable<IConfigurationSection> GetChildren() => [];

        public IChangeToken GetReloadToken() => throw new NotSupportedException();

        public IConfigurationSection GetSection(string key) => throw new NotSupportedException();
    }
}
