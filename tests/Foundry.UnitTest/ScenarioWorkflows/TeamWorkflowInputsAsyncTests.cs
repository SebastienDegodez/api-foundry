using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.TeamSpace;

namespace Foundry.UnitTest.ScenarioWorkflows;

/// <summary>What a team space brings to the workflows, read asynchronously, is what the synchronous reads bring.</summary>
public sealed class TeamWorkflowInputsAsyncTests
{
    private static readonly TeamSpaceId Orders = new("orders-team");

    [Fact]
    public async Task The_async_inputs_are_the_synchronous_inputs()
    {
        var token = TestContext.Current.CancellationToken;
        var team = TeamInputs.Of(Orders, new ClaireLinks(Orders), new InMemoryTeamFolder(), new PaymentsTraffic());

        Assert.Equal(team.DeclaredLinks(Orders), await team.DeclaredLinksAsync(Orders, token));
        Assert.Equal(team.DeclaredTransitions(Orders), await team.DeclaredTransitionsAsync(Orders, token));
        Assert.Equal(team.DisabledAlgorithms(Orders).Names, (await team.DisabledAlgorithmsAsync(Orders, token)).Names);
        Assert.Equal(team.StepPatterns(Orders), await team.StepPatternsAsync(Orders, token));
        Assert.Equal(team.Exchanges(Orders), await team.ExchangesAsync(Orders, token));
    }
}
