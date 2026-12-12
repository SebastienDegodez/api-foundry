using Foundry.Application.Design;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;

namespace Foundry.UnitTest.ScenarioWorkflows;

/// <summary>The bounds of the feature files read for the workflows (E3.1): count, size and unreadable files.</summary>
public sealed class ScenarioFeatureReaderTests
{
    private const int LongestFeature = 256 * 1024;

    private sealed class Scripted(Func<FeatureDocument, IReadOnlyList<Scenario>> read) : IScenarioReaderGateway
    {
        public IReadOnlyList<Scenario> Read(FeatureDocument feature) => read(feature);
    }

    private static Scenario ScenarioOf(string path) => Scenario.Of(path, "s", [], new ScenarioSteps([], ["a step"]), ScenarioRows.None());

    private static ScenarioFeatureReader Reader(Func<FeatureDocument, IReadOnlyList<Scenario>>? read = null) =>
        new(new Scripted(read ?? (feature => [ScenarioOf(feature.Path)])));

    private static List<FeatureDocument> Features(int count) => [.. Enumerable.Range(1, count).Select(index => new FeatureDocument($"f{index}.feature", "Feature: f"))];

    [Theory]
    [InlineData(1, 1, 0)]
    [InlineData(20, 20, 0)]
    [InlineData(21, 20, 1)]
    [InlineData(25, 20, 5)]
    public void AtMostTwentyFeaturesAreReadAndTheOthersAreCounted(int sent, int read, int unread)
    {
        var scenarios = Reader().Read(Features(sent));

        Assert.Equal(read, scenarios.Scenarios.Count);
        Assert.Equal(unread, scenarios.Unread);
    }

    [Fact]
    public void NoFeatureReadsNoScenarioAndCountsNothing()
    {
        var scenarios = Reader().Read([]);

        Assert.Empty(scenarios.Scenarios);
        Assert.Equal(0, scenarios.Unread);
    }

    [Theory]
    [InlineData(LongestFeature, 1, 0)]
    [InlineData(LongestFeature + 1, 0, 1)]
    public void AFeatureOfMoreThan256KilobytesIsNotRead(int length, int read, int unread)
    {
        var scenarios = Reader().Read([new FeatureDocument("big.feature", new string('x', length))]);

        Assert.Equal(read, scenarios.Scenarios.Count);
        Assert.Equal(unread, scenarios.Unread);
    }

    [Fact]
    public void AFeatureTheReaderCannotReadIsCountedAndTheOthersAreKept()
    {
        var reader = Reader(feature => feature.Path == "broken.feature" ? throw new InvalidOperationException("no") : [ScenarioOf(feature.Path)]);

        var scenarios = reader.Read([new FeatureDocument("broken.feature", "x"), new FeatureDocument("fine.feature", "x")]);

        Assert.Equal(["fine.feature"], scenarios.Scenarios.Select(scenario => scenario.Reference().Feature).ToList());
        Assert.Equal(1, scenarios.Unread);
    }

    [Fact]
    public void AnOutOfMemoryIsNotHidden() =>
#pragma warning disable CA2201 // The reader of the test raises the runtime's own exception to prove it is not swallowed.
        Assert.Throws<OutOfMemoryException>(() => Reader(_ => throw new OutOfMemoryException()).Read([new FeatureDocument("a.feature", "x")]));
#pragma warning restore CA2201
}
