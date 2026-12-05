namespace Foundry.UnitTest.TeamSpace;

public sealed class PendingScenariosTest
{
    private static readonly string[] Features =
    [
        Path.Combine(AppContext.BaseDirectory, "TeamSpace", "team-space.feature.copy"),
        Path.Combine(AppContext.BaseDirectory, "ContractCompatibility", "contract-compatibility.feature.copy"),
        Path.Combine(AppContext.BaseDirectory, "TrafficReception", "traffic-reception.feature.copy"),
        Path.Combine(AppContext.BaseDirectory, "HarImport", "har-import.feature.copy"),
    ];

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
        var skeleton = File.ReadAllLines(Features[0]).Select(line => line.Trim()).First(line => line.StartsWith("Scenario: S1_", StringComparison.Ordinal))["Scenario:".Length..].Trim();

        Assert.DoesNotContain(skeleton, PendingScenarios.Names);
    }
}
