namespace Foundry.UnitTest.TeamSpace;

public sealed class PendingScenariosTest
{
    private static readonly string Feature = Path.Combine(AppContext.BaseDirectory, "TeamSpace", "team-space.feature.copy");

    [Fact]
    public void Every_pending_scenario_is_a_scenario_of_the_feature()
    {
        var scenarios = File.ReadAllLines(Feature)
            .Select(line => line.Trim())
            .Where(line => line.StartsWith("Scenario:", StringComparison.Ordinal))
            .Select(line => line["Scenario:".Length..].Trim())
            .ToList();

        Assert.All(PendingScenarios.Names, name => Assert.Contains(name, scenarios));
    }

    [Fact]
    public void The_walking_skeleton_is_never_pending()
    {
        Assert.DoesNotContain(PendingScenarios.Names, name => name.StartsWith("S1_", StringComparison.Ordinal));
    }
}
