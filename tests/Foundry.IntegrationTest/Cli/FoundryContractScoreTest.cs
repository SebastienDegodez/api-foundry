using System.Text.Json;
using Foundry.Cli;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// Foundry keeps to the grid it gives the others (#1048): the points of its own contract never go down. A change that earns points raises these
/// numbers; one that loses some is corrected.
/// </summary>
public sealed class FoundryContractScoreTest
{
    private const int LeastForAgents = 120;
    private const int LeastForHumans = 108;

    [Fact]
    public async Task The_points_of_the_contract_of_Foundry_never_go_down()
    {
        var run = await CliRun.Of("score", "--json", Path.Combine("..", "ApiContract", "foundry-api.yaml"));

        Assert.Equal(ExitCode.Valid, run.ExitCode);
        using var score = JsonDocument.Parse(run.Output);
        Assert.InRange(EarnedBy("agents", score), LeastForAgents, int.MaxValue);
        Assert.InRange(EarnedBy("humans", score), LeastForHumans, int.MaxValue);
    }

    private static int EarnedBy(string audience, JsonDocument score) => score.RootElement.GetProperty(audience).GetProperty("earned").GetInt32();
}
