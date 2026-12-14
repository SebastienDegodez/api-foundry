using Foundry.Api.Security;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;

namespace Foundry.Api.Proposals;

/// <summary>
/// The contracts proposed from the traffic of the team space's flows without a contract (FR-107): listed, the most recent
/// first (<c>GET /api/proposed-contracts</c>), read whole (<c>GET /api/proposed-contracts/{id}</c>), accepted
/// (<c>POST /api/proposed-contracts/{id}/accept</c>) or rejected with an optional reason
/// (<c>POST /api/proposed-contracts/{id}/reject</c>, body <c>{ "reason": "…" }</c>) by the caller, whose name the decision
/// journal keeps (E1.13); a decision answers the contract as it now is. Another team space's contract answers 404
/// (<c>ProposedContractNotFound</c>), a decided one refuses a decision with 409 (<c>ProposedContractAlreadyDecided</c>).
/// </summary>
internal static class ProposedContractEndpoints
{
    public static RouteGroupBuilder MapProposedContracts(this RouteGroupBuilder api)
    {
        var contracts = api.MapGroup("/proposed-contracts");
        contracts.MapGet("", (HttpContext context, CallerTeamSpace caller, ListProposedContractsUseCase proposedContracts) =>
            ProposedContractListView.Of(proposedContracts.Handle(new ListProposedContractsQuery(caller.Of(context)))));
        contracts.MapGet("/{id}", (string id, HttpContext context, CallerTeamSpace caller, RetrieveProposedContractUseCase retrieve) =>
            ProposedContractView.Of(retrieve.Handle(new RetrieveProposedContractQuery(caller.Of(context), id))));
        contracts.MapPost("/{id}/accept", (string id, HttpContext context, CallerTeamSpace caller, AcceptProposedContractUseCase accept,
            RetrieveProposedContractUseCase retrieve) =>
        {
            var asking = ProposalCaller.Of(context, caller);
            accept.Handle(new AcceptProposedContractCommand(asking.TeamSpace, new ProposedContractId(id), asking.Reviewer));
            return ProposedContractView.Of(retrieve.Handle(new RetrieveProposedContractQuery(asking.TeamSpace, id)));
        });
        contracts.MapPost("/{id}/reject", (string id, ProposedContractRejection? rejection, HttpContext context, CallerTeamSpace caller,
            RejectProposedContractUseCase reject, RetrieveProposedContractUseCase retrieve) =>
        {
            var asking = ProposalCaller.Of(context, caller);
            reject.Handle(new RejectProposedContractCommand(asking.TeamSpace, new ProposedContractId(id), asking.Reviewer,
                new DecisionReason(rejection?.Reason?.Trim() ?? string.Empty)));
            return ProposedContractView.Of(retrieve.Handle(new RetrieveProposedContractQuery(asking.TeamSpace, id)));
        });
        return api;
    }
}
