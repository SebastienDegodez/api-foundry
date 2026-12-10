using Foundry.Api.Security;
using Foundry.Application.Proposal;

namespace Foundry.Api.Proposals;

/// <summary>The contracts proposed from the traffic of the team space's flows without a contract (<c>GET /api/proposed-contracts</c>, FR-107).</summary>
internal static class ProposedContractEndpoints
{
    public static RouteGroupBuilder MapProposedContracts(this RouteGroupBuilder api)
    {
        api.MapGet("/proposed-contracts", (HttpContext context, CallerTeamSpace caller, ListProposedContractsUseCase proposedContracts) =>
            ProposedContractListView.Of(proposedContracts.Handle(new ListProposedContractsQuery(caller.Of(context)))));
        return api;
    }
}
