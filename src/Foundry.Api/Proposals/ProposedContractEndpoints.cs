using Foundry.Api.Security;
using Foundry.Api.Shared;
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
        contracts.MapGet("", async (Paging paging, HttpContext context, CallerTeamSpace caller, ListProposedContractsUseCase proposedContracts, CancellationToken cancellation) =>
            paging.Of(ProposedContractListView.Of(await proposedContracts.HandleAsync(new ListProposedContractsQuery(caller.Of(context)), cancellation)), answer => answer.Contracts, (answer, rows) => answer with { Contracts = rows }));
        contracts.MapGet("/{id}", async (string id, HttpContext context, CallerTeamSpace caller, RetrieveProposedContractUseCase retrieve, CancellationToken cancellation) =>
            ProposedContractView.Of(await retrieve.HandleAsync(new RetrieveProposedContractQuery(caller.Of(context), id), cancellation)));
        contracts.MapPost("/{id}/accept", async (string id, HttpContext context, CallerTeamSpace caller, AcceptProposedContractUseCase accept,
            RetrieveProposedContractUseCase retrieve, IHostApplicationLifetime lifetime) =>
        {
            var asking = ProposalCaller.Of(context, caller);
            await accept.HandleAsync(new AcceptProposedContractCommand(asking.TeamSpace, new ProposedContractId(id), asking.Reviewer), lifetime.ApplicationStopping);
            return ProposedContractView.Of(await retrieve.HandleAsync(new RetrieveProposedContractQuery(asking.TeamSpace, id), context.RequestAborted));
        });
        contracts.MapPost("/{id}/reject", async (string id, ProposedContractRejection? rejection, HttpContext context, CallerTeamSpace caller,
            RejectProposedContractUseCase reject, RetrieveProposedContractUseCase retrieve, IHostApplicationLifetime lifetime) =>
        {
            var asking = ProposalCaller.Of(context, caller);
            await reject.HandleAsync(new RejectProposedContractCommand(asking.TeamSpace, new ProposedContractId(id), asking.Reviewer,
                rejection?.Reason?.Trim() is { } reason ? new DecisionReason(reason) : DecisionReason.None()), lifetime.ApplicationStopping);
            return ProposedContractView.Of(await retrieve.HandleAsync(new RetrieveProposedContractQuery(asking.TeamSpace, id), context.RequestAborted));
        });
        return api;
    }
}
