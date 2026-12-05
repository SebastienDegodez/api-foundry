namespace Foundry.UnitTest.TeamSpace;

public sealed class PendingScenariosTest
{
    private static readonly string[] Features = [.. Directory.GetFiles(AppContext.BaseDirectory, "*.feature.copy", SearchOption.AllDirectories)];

    [Fact]
    public void Every_pending_scenario_is_a_scenario_of_the_feature()
    {
        var scenarios = Features.SelectMany(File.ReadAllLines)
            .Select(line => line.Trim())
            .Where(line => line.StartsWith("Scenario:", StringComparison.Ordinal))
            .Select(line => line["Scenario:".Length..].Trim())
            .ToList();

        Assert.All(PendingScenarios.Names, name => Assert.Contains(name, scenarios));
    }

    [Fact]
    public void The_walking_skeleton_is_never_pending()
    {
        var skeletons = Features.SelectMany(File.ReadAllLines)
            .Select(line => line.Trim())
            .Zip(Features.SelectMany(File.ReadAllLines).Select(line => line.Trim()).Skip(1))
            .Where(pair => pair.First.Contains("@walking-skeleton", StringComparison.Ordinal) && pair.Second.StartsWith("Scenario:", StringComparison.Ordinal))
            .Select(pair => pair.Second["Scenario:".Length..].Trim())
            .ToList();

        Assert.NotEmpty(skeletons);
        Assert.Empty(PendingScenarios.Names.Intersect(skeletons));
    }
}
