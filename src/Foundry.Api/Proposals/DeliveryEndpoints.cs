using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Proposals;

/// <summary>
/// What follows the review of a proposal: opening its pull request onto a base branch of a repository (E1.5; the approval
/// first when nobody approved yet, the person who opens it journaled) and reading where its automatic merge stands (E4.3,
/// read only).
/// </summary>
internal static class DeliveryEndpoints
{
    public static RouteGroupBuilder MapProposalDelivery(this RouteGroupBuilder proposals)
    {
        proposals.MapPost("/{id}/pull-request", async (string id, PullRequestTarget? target, HttpContext context, CallerTeamSpace caller, OpenPullRequestUseCase open,
            RetrieveOpenedPullRequestUseCase retrieve, IHostApplicationLifetime lifetime) =>
        {
            var asking = ProposalCaller.Of(context, caller);
            var onto = target ?? new PullRequestTarget(null, null, null);
            MalformedRequestException.RequireGiven(("repository", onto.Repository), ("base", onto.Base));
            var proposal = new ProposalId(id);
            await open.HandleAsync(new OpenPullRequestCommand(proposal, asking.TeamSpace,
                RepositoryBranch.Of(Forge.Named(onto.Forge ?? "github"), onto.Repository!, onto.Base!), asking.Reviewer), lifetime.ApplicationStopping);
            var opened = await retrieve.HandleAsync(new RetrieveOpenedPullRequestQuery(proposal, asking.TeamSpace), context.RequestAborted);
            return TypedResults.Created(opened.Address, OpenedPullRequestView.Of(opened));
        }).TakesAnIdempotencyKey();
        proposals.MapGet("/{id}/automatic-merge", async (string id, HttpContext context, CallerTeamSpace caller, RetrieveAutomaticMergeUseCase retrieve, CancellationToken cancellation) =>
            AutomaticMergeView.Of(await retrieve.HandleAsync(new RetrieveAutomaticMergeQuery(new ProposalId(id), caller.Of(context)), cancellation)));
        return proposals;
    }
}
