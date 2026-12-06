namespace Foundry.UnitTest.TeamSpace;

public sealed class PendingScenariosTest
{
    private static readonly string[] Features = [.. Directory.GetFiles(AppContext.BaseDirectory, "*.feature.copy", SearchOption.AllDirectories)];

    [Fact]
    public void Every_pending_scenario_is_a_scenario_of_the_feature()
    {
        var scenarios = Features.SelectMany(File.ReadAllLines)
            .Select(line => line.Trim())
            .Where(line => line.StartsWith("Scenario:", StringComparison.Ordinal) || line.StartsWith("Scenario Outline:", StringComparison.Ordinal))
            .Select(line => line[(line.IndexOf(':', StringComparison.Ordinal) + 1)..].Trim())
            .ToList();

        Assert.All(PendingScenarios.Names, name => Assert.Contains(name, scenarios));
    }

    [Fact]
    public void The_walking_skeleton_is_never_pending()
    {
        // contract-compatibility.feature is the exception: its whole story (audit, correction, preview, pull request)
        // is not ported yet (EP-010-S04, EP-013), so its walking skeleton waits with the eight other scenarios.
        // contract-correction.feature is the same: its walking skeleton reads the preview (EP-011-S13 #312).
        // har-import.feature is the other: its Background needs Test design's ListServedHosts (not ported yet), so all
        // its scenarios, the walking skeleton included, wait (EP-012-S02).
        // pipeline-generation.feature and languages.feature are the last: their walking skeletons chain CheckDelivery and
        // PreparePullRequestDescription, use cases of the proposal half (EP-011-S11, M4).
        var lines = Features.Where(feature => !feature.Contains("contract-compatibility", StringComparison.Ordinal)
                && !feature.Contains("contract-correction", StringComparison.Ordinal)
                && !feature.Contains("har-import", StringComparison.Ordinal)
                && !feature.Contains("pipeline-generation", StringComparison.Ordinal)
                && !feature.Contains("languages", StringComparison.Ordinal))
            .SelectMany(File.ReadAllLines)
            .Select(line => line.Trim())
            .ToList();
        var skeletons = lines
            .Zip(lines.Skip(1))
            .Where(pair => pair.First.Contains("@walking-skeleton", StringComparison.Ordinal) && pair.Second.StartsWith("Scenario:", StringComparison.Ordinal))
            .Select(pair => pair.Second["Scenario:".Length..].Trim())
            .ToList();

        Assert.NotEmpty(skeletons);
        Assert.Empty(PendingScenarios.Names.Intersect(skeletons));
    }
}
