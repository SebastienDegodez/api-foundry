using Foundry.Domain.Design;

namespace Foundry.UnitTest.ScenarioWorkflows;

/// <summary>The bounds of the feature files read for the workflows (E3.1): count, size and unreadable files.</summary>
public sealed class ScenarioFeatureReadsTests
{
    private const int LongestFeature = 256 * 1024;

    private static Scenario ScenarioOf(string path) => Scenario.Of(path, "s", [], new ScenarioSteps([], ["a step"]), ScenarioRows.None());

    private static ScenarioFeatureReads.FeatureScenarios Read(IReadOnlyList<FeatureDocument> features, Func<FeatureDocument, IReadOnlyList<Scenario>?>? read = null) =>
        ScenarioFeatureReads.Read(features, read ?? (feature => [ScenarioOf(feature.Path)]));

    private static List<FeatureDocument> Features(int count) => [.. Enumerable.Range(1, count).Select(index => new FeatureDocument($"f{index}.feature", "Feature: f"))];

    [Theory]
    [InlineData(1, 1, 0)]
    [InlineData(20, 20, 0)]
    [InlineData(21, 20, 1)]
    [InlineData(25, 20, 5)]
    public void AtMostTwentyFeaturesAreReadAndTheOthersAreCounted(int sent, int read, int unread)
    {
        var scenarios = Read(Features(sent));

        Assert.Equal(read, scenarios.Scenarios.Count);
        Assert.Equal(unread, scenarios.Unread);
    }

    [Fact]
    public void NoFeatureReadsNoScenarioAndCountsNothing()
    {
        var scenarios = Read([]);

        Assert.Empty(scenarios.Scenarios);
        Assert.Equal(0, scenarios.Unread);
    }

    [Theory]
    [InlineData(LongestFeature, 1, 0)]
    [InlineData(LongestFeature + 1, 0, 1)]
    public void AFeatureOfMoreThan256KilobytesIsNotRead(int length, int read, int unread)
    {
        var scenarios = Read([new FeatureDocument("big.feature", new string('x', length))]);

        Assert.Equal(read, scenarios.Scenarios.Count);
        Assert.Equal(unread, scenarios.Unread);
    }

    [Fact]
    public void AFeatureTheReaderCannotReadIsCountedAndTheOthersAreKept()
    {
        var scenarios = Read(
            [new FeatureDocument("broken.feature", "x"), new FeatureDocument("fine.feature", "x")],
            feature => feature.Path == "broken.feature" ? throw new InvalidOperationException("no") : [ScenarioOf(feature.Path)]);

        Assert.Equal(["fine.feature"], scenarios.Scenarios.Select(scenario => scenario.Reference().Feature).ToList());
        Assert.Equal(1, scenarios.Unread);
    }

    [Fact]
    public void AnOutOfMemoryIsNotHidden() =>
#pragma warning disable CA2201 // The reader of the test raises the runtime's own exception to prove it is not swallowed.
        Assert.Throws<OutOfMemoryException>(() => Read([new FeatureDocument("a.feature", "x")], _ => throw new OutOfMemoryException()));
#pragma warning restore CA2201
}
