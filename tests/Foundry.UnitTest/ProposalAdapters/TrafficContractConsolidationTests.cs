using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Application.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposals;

namespace Foundry.UnitTest.ProposalAdapters;

/// <summary>
/// Proposal and decision consolidates a flow's contract through Test design's published query: the adapter translates the
/// plain record into its own read model and Test design's refusals into its own exceptions (E2.4).
/// </summary>
public sealed class TrafficContractConsolidationTests
{
    private static readonly TeamSpaceId Team = new("orders-team");
    private static readonly ApiIdentity OrderApi = ApiIdentity.Of("Order API", "1.3");
    private static readonly ApiIdentity BillingApi = ApiIdentity.Of("Billing API", "1.0");

    [Fact]
    public async Task The_consolidated_contract_is_translated_from_the_published_record()
    {
        var published = new PublishedConsolidatedContract("orders-service", ["schema.inference v1"], [], [], 0, [], "openapi: 3.1.0");

        var view = await new TrafficContractConsolidation(new Published(published))
            .ConsolidateAsync(Team, "orders-service", TestContext.Current.CancellationToken);

        Assert.Equal("orders-service", view.Flow);
        Assert.Equal("openapi: 3.1.0", view.Document);
    }

    [Fact]
    public async Task A_flow_bound_to_a_contract_is_proposal_s_own_refusal()
    {
        var refusal = await Assert.ThrowsAsync<ProposedFlowBoundException>(
            async () => await new TrafficContractConsolidation(new Published(null, new TrafficFlowBoundException("orders-service", [OrderApi, BillingApi])))
                .ConsolidateAsync(Team, "orders-service", TestContext.Current.CancellationToken));

        Assert.Equal("orders-service", refusal.Flow);
        Assert.Equal([OrderApi, BillingApi], refusal.Apis);
        Assert.IsType<TrafficFlowBoundException>(refusal.InnerException);
    }

    [Fact]
    public async Task A_flow_the_team_space_never_observed_is_proposal_s_own_refusal()
    {
        var refusal = await Assert.ThrowsAsync<ProposedFlowNotFoundException>(
            async () => await new TrafficContractConsolidation(new Published(null, new TrafficFlowNotFoundException("nowhere")))
                .ConsolidateAsync(Team, "nowhere", TestContext.Current.CancellationToken));

        Assert.Equal("nowhere", refusal.Flow);
        Assert.IsType<TrafficFlowNotFoundException>(refusal.InnerException);
    }

    private sealed class Published(PublishedConsolidatedContract? answer, Exception? refusal = null) : IDesignTrafficContracts
    {
        public ValueTask<PublishedConsolidatedContract> ConsolidateAsync(TeamSpaceId teamSpaceId, string flowName, CancellationToken cancellationToken) =>
            refusal is null ? ValueTask.FromResult(answer!) : ValueTask.FromException<PublishedConsolidatedContract>(refusal);
    }
}
