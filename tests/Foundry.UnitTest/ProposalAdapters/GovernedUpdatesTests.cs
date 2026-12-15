using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Proposals;

namespace Foundry.UnitTest.ProposalAdapters;

/// <summary>
/// Proposal and decision reads the update of a contract through Contract governance's published query: the adapter translates
/// the refusal of the departures into Proposal's own exception (E2.10, E2.13, §11 Isolation).
/// </summary>
public sealed class GovernedUpdatesTests
{
    [Fact]
    public async Task An_api_the_team_space_sees_no_divergence_of_is_proposal_s_own_refusal()
    {
        var refusal = await Assert.ThrowsAsync<ProposedDivergenceNotFoundException>(
            async () => await new GovernedUpdates(new Updates(new ContractDeparturesNotFoundException("Order API 1.3")))
                .UpdateAsync(new TeamSpaceId("orders-team"), ApiIdentity.Of("Order API", "1.3"), TestContext.Current.CancellationToken));

        Assert.Equal("Order API 1.3", refusal.Api);
        Assert.Equal(ProposedDivergenceNotFoundException.Reason, refusal.Message);
        Assert.IsType<ContractDeparturesNotFoundException>(refusal.InnerException);
    }

    private sealed class Updates(Exception refusal) : IContractUpdates
    {
        public ValueTask<ContractCorrectionViewModel> UpdateAsync(UpdateContractToTrafficQuery query, CancellationToken cancellationToken) =>
            ValueTask.FromException<ContractCorrectionViewModel>(refusal);
    }
}
