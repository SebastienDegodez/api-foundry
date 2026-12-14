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

        Assert.Equal(await team.DeclaredLinksAsync(Orders, TestContext.Current.CancellationToken), await team.DeclaredLinksAsync(Orders, token));
        Assert.Equal(await team.DeclaredTransitionsAsync(Orders, TestContext.Current.CancellationToken), await team.DeclaredTransitionsAsync(Orders, token));
        Assert.Equal((await team.DisabledAlgorithmsAsync(Orders, TestContext.Current.CancellationToken)).Names, (await team.DisabledAlgorithmsAsync(Orders, token)).Names);
        Assert.Equal(await team.StepPatternsAsync(Orders, TestContext.Current.CancellationToken), await team.StepPatternsAsync(Orders, token));
        Assert.Equal(await team.ExchangesAsync(Orders, TestContext.Current.CancellationToken), await team.ExchangesAsync(Orders, token));
    }
}
