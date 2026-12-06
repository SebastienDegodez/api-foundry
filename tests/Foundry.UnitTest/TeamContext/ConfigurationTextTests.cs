using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>The confidence threshold of <c>.foundry/config.yaml</c>, read and revised without touching any other line (E5.3). Port of ConfigurationTextTest.java.</summary>
public sealed class ConfigurationTextTests
{
    private static readonly ConfidenceThreshold Ninety = ConfidenceThreshold.Written("0.90");

    public static TheoryData<string, string> Thresholds => new()
    {
        { "seed: 4211\nconfidenceThreshold: 0.75\n", "0.75" },
        { "confidenceThreshold: \"0.7\"\n", "0.70" },
        { "confidenceThreshold: '0.65' # team rule\n", "0.65" },
        { "seed: 4211\n", "0.80" },
        { "", "0.80" },
        { "review:\n  confidenceThreshold: 0.5\n", "0.80" },
    };

    [Theory]
    [MemberData(nameof(Thresholds))]
    public void ReadsTheTopLevelThreshold(string configuration, string threshold)
    {
        Assert.Equal(threshold, new ConfigurationText(configuration).Threshold().Text());
    }

    [Theory]
    [InlineData("confidenceThreshold: 0.90\nautoAccept: true\n", true)]
    [InlineData("seed: 1\r\nconfidenceThreshold: 0.90\r\nautoAccept: true\r\n", true)]
    [InlineData("confidenceThreshold: 0.90\nautoAccept:\ttrue # team rule\n", true)]
    [InlineData("confidenceThreshold: 0.90\nautoAccept:true\n", false)]
    [InlineData("confidenceThreshold: 0.90\nautoAccept: true", true)]
    [InlineData("---\nconfidenceThreshold: 0.90\nautoAccept: true\n", true)]
    [InlineData("# team\n---\nconfidenceThreshold: 0.90\nautoAccept: true\n", true)]
    [InlineData("autoAccept: true\n", false)]
    [InlineData("confidenceThreshold: 0.90\nautoAccept: yes\n", false)]
    [InlineData("confidenceThreshold: 0.90\nautoAccept: \"true\"\n", false)]
    [InlineData("confidenceThreshold: 0.90\nautoAccept: trueish\n", false)]
    [InlineData("confidenceThreshold: 0.90\n# autoAccept: true\n", false)]
    [InlineData("confidenceThreshold: 0.90\nreview:\n  autoAccept: true\n", false)]
    [InlineData("confidenceThreshold: 0.90\nautoAccept: true\nautoAccept: false\n", false)]
    [InlineData("confidenceThreshold: 0.90\nautoAccept: false\nautoAccept: true\n", true)]
    [InlineData("confidenceThreshold: 0.90\nautoAccept: true\n---\nautoAccept: false\n", false)]
    [InlineData("confidenceThreshold: 0.90\nautoAccept: true\n...\n", false)]
    [InlineData("confidenceThreshold: 0.90\nautoAccept: true\n--- # next\n", false)]
    [InlineData("", false)]
    public void AllowsAutomaticAcceptanceOnlyByTheLastTopLevelAutoAcceptTrueOfASingleDocumentWithAnExplicitThreshold(
        string configuration, bool allowed)
    {
        Assert.Equal(allowed, new ConfigurationText(configuration).AllowsAutomaticAcceptance());
    }

    [Theory]
    [InlineData("confidenceThreshold: 0.90\nautoAccept: true\nautoMerge: true\n", true)]
    [InlineData("confidenceThreshold: 0.90\nautoMerge: true # merge too\nautoAccept: true\n", true)]
    [InlineData("confidenceThreshold: 0.90\nautoMerge: true\n", false)]
    [InlineData("confidenceThreshold: 0.90\nautoAccept: false\nautoMerge: true\n", false)]
    [InlineData("autoAccept: true\nautoMerge: true\n", false)]
    [InlineData("confidenceThreshold: 0.90\nautoAccept: true\n", false)]
    [InlineData("confidenceThreshold: 0.90\nautoAccept: true\nautoMerge:true\n", false)]
    [InlineData("confidenceThreshold: 0.90\nautoAccept: true\nautoMerge: yes\n", false)]
    [InlineData("confidenceThreshold: 0.90\nautoAccept: true\nreview:\n  autoMerge: true\n", false)]
    [InlineData("confidenceThreshold: 0.90\nautoAccept: true\nautoMerge: true\nautoMerge: false\n", false)]
    [InlineData("confidenceThreshold: 0.90\nautoAccept: true\nautoMerge: true\n---\nseed: 1\n", false)]
    public void AllowsAutomaticMergeOnlyByTheLastTopLevelAutoMergeTrueWhileAutomaticAcceptanceIsAllowed(
        string configuration, bool allowed)
    {
        Assert.Equal(allowed, new ConfigurationText(configuration).AllowsAutomaticMerge());
    }

    public static TheoryData<string, string> AbsentKeys => new()
    {
        { "seed: 4211\n", "seed: 4211\nconfidenceThreshold: 0.90\n" },
        { "seed: 4211", "seed: 4211\nconfidenceThreshold: 0.90\n" },
        { "", "confidenceThreshold: 0.90\n" },
        { "seed: 4211\r\n", "seed: 4211\r\nconfidenceThreshold: 0.90\r\n" },
        { "seed: 4211\r\nprLanguage: fr", "seed: 4211\r\nprLanguage: fr\r\nconfidenceThreshold: 0.90\r\n" },
    };

    [Theory]
    [MemberData(nameof(AbsentKeys))]
    public void AddsTheThresholdLineAtTheEndWhenTheKeyIsAbsent(string configuration, string revised)
    {
        Assert.Equal(revised, new ConfigurationText(configuration).WithThreshold(Ninety).Value);
    }

    /// <summary>YAML ends a line at a lone carriage return too: a later line written after one is still read.</summary>
    [Fact]
    public void ALineAfterALoneCarriageReturnIsRead()
    {
        Assert.False(new ConfigurationText("confidenceThreshold: 0.9\rautoAccept: true\rautoAccept: false\r").AllowsAutomaticAcceptance());
        Assert.False(new ConfigurationText("confidenceThreshold: 0.9\rautoAccept: true\r---\rautoAccept: true\r").AllowsAutomaticAcceptance());
        Assert.True(new ConfigurationText("confidenceThreshold: 0.9\rautoAccept: true\r").AllowsAutomaticAcceptance());
    }
}
