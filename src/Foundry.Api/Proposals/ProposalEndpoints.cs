using Foundry.Api.Shared;
using Foundry.Api.Security;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;

namespace Foundry.Api.Proposals;

/// <summary>
/// The review of a proposal (E1.5, E1.10, E1.13, E4.3, E5.1): read it, accept, reject, correct an item or cancel its
/// automatic acceptance, approve it, download its examples, read and rewrite its pull request description, preview what
/// it lets out and run its checks. Translates each request into the use case's input; the rules live in Proposal and
/// decision.
/// </summary>
internal static class ProposalEndpoints
{
    /// <summary>The most characters read of a pull request text, well past what a pull request holds, which refuses it with its own limit.</summary>
    private const int LongestText = 1024 * 1024;

    /// <summary>The addresses a proposal is asked at, each followed by its identifier to take it back: whoever created one knows how to undo it.</summary>
    private static readonly string[] Askings = ["/proposals", "/proposals/microcks", "/proposals/repository", "/proposals/scenarios", "/traffic/candidates", "/workflows/arazzo-examples"];

    public static RouteGroupBuilder MapProposalDiscarding(this RouteGroupBuilder api)
    {
        foreach (var address in Askings)
        {
            api.MapDelete(address + "/{id}", async (string id, HttpContext context, CallerTeamSpace caller, DiscardProposalUseCase discard, IHostApplicationLifetime lifetime) =>
            {
                var asking = ProposalCaller.Of(context, caller);
                await discard.HandleAsync(new DiscardProposalCommand(new ProposalId(id), asking.TeamSpace, asking.Reviewer), lifetime.ApplicationStopping);
                return TypedResults.NoContent();
            });
        }

        return api;
    }

    public static RouteGroupBuilder MapProposalReview(this RouteGroupBuilder proposals)
    {
        proposals.MapGet("/{id}", (string id, HttpContext context, CallerTeamSpace caller, RetrieveProposalUseCase retrieve, CancellationToken cancellation) =>
            Review(retrieve, new ProposalId(id), ProposalCaller.Of(context, caller), cancellation));
        proposals.MapPost("/{id}/items/accept", async (string id, ItemDecision? decision, HttpContext context, CallerTeamSpace caller, AcceptItemUseCase accept, RetrieveProposalUseCase retrieve, IHostApplicationLifetime lifetime) =>
        {
            var asking = ProposalCaller.Of(context, caller);
            await accept.HandleAsync(new AcceptItemCommand(new ProposalId(id), asking.TeamSpace, ItemDecision.KeyOf(decision), asking.Reviewer), lifetime.ApplicationStopping);
            return await Review(retrieve, new ProposalId(id), asking, context.RequestAborted);
        });
        proposals.MapPost("/{id}/items/reject", async (string id, ItemDecision? decision, HttpContext context, CallerTeamSpace caller, RejectItemUseCase reject, RetrieveProposalUseCase retrieve, IHostApplicationLifetime lifetime) =>
        {
            var asking = ProposalCaller.Of(context, caller);
            await reject.HandleAsync(new RejectItemCommand(new ProposalId(id), asking.TeamSpace, ItemDecision.KeyOf(decision), asking.Reviewer, decision!.DecisionReason()), lifetime.ApplicationStopping);
            return await Review(retrieve, new ProposalId(id), asking, context.RequestAborted);
        });
        proposals.MapPost("/{id}/items/cancel-acceptance", async (string id, ItemDecision? decision, HttpContext context, CallerTeamSpace caller,
            CancelAutomaticAcceptanceUseCase cancel, RetrieveProposalUseCase retrieve, RetrieveWithdrawalUseCase withdrawals, IHostApplicationLifetime lifetime) =>
        {
            var asking = ProposalCaller.Of(context, caller);
            var withdrawalId = new ProposalId(Guid.NewGuid().ToString());
            await cancel.HandleAsync(new CancelAutomaticAcceptanceCommand(new ProposalId(id), asking.TeamSpace, ItemDecision.KeyOf(decision), asking.Reviewer,
                withdrawalId), lifetime.ApplicationStopping);
            var withdrawal = await withdrawals.HandleAsync(new RetrieveWithdrawalQuery(asking.TeamSpace, withdrawalId), context.RequestAborted);
            return new CancellationView(await Review(retrieve, new ProposalId(id), asking, context.RequestAborted), withdrawal?.Value);
        });
        proposals.MapPost("/{id}/items/correct", async (string id, ItemCorrection? correction, HttpContext context, CallerTeamSpace caller, CorrectItemUseCase correct, RetrieveProposalUseCase retrieve, IHostApplicationLifetime lifetime) =>
        {
            var asking = ProposalCaller.Of(context, caller);
            var corrected = ItemCorrection.Of(correction);
            await correct.HandleAsync(new CorrectItemCommand(new ProposalId(id), asking.TeamSpace, ItemDecision.KeyOf(correction!.Item()), asking.Reviewer, corrected), lifetime.ApplicationStopping);
            return await Review(retrieve, new ProposalId(id), asking, context.RequestAborted);
        }).WithMetadata(new LongText("value", EditedValueInput.Longest));
        proposals.MapPost("/{id}/approval", async (string id, HttpContext context, CallerTeamSpace caller, ApproveProposalUseCase approve, RetrieveProposalUseCase retrieve, IHostApplicationLifetime lifetime) =>
        {
            var asking = ProposalCaller.Of(context, caller);
            await approve.HandleAsync(new ApproveProposalCommand(new ProposalId(id), asking.TeamSpace), lifetime.ApplicationStopping);
            return await Review(retrieve, new ProposalId(id), asking, context.RequestAborted);
        });
        proposals.MapGet("/{id}/archive", async (string id, HttpContext context, CallerTeamSpace caller, DownloadExamplesArchiveUseCase download, CancellationToken cancellation) =>
        {
            var archive = await download.HandleAsync(new DownloadExamplesArchiveQuery(new ProposalId(id), caller.Of(context)), cancellation);
            context.Response.Headers.ContentDisposition = "attachment; filename=\"" + archive.ArchiveName.Value + "\"";
            return Results.Bytes(archive.Content, "application/zip");
        });
        proposals.MapGet("/{id}/pull-request-description", async (string id, HttpContext context, CallerTeamSpace caller, PreparePullRequestDescriptionUseCase prepare, CancellationToken cancellation) =>
            PullRequestDescriptionView.Of(await prepare.HandleAsync(new PreparePullRequestDescriptionQuery(new ProposalId(id), caller.Of(context)), cancellation)));
        proposals.MapPut("/{id}/pull-request-description", async (string id, PullRequestTextInput? text, HttpContext context, CallerTeamSpace caller,
            EditPullRequestDescriptionUseCase edit, PreparePullRequestDescriptionUseCase prepare, IHostApplicationLifetime lifetime) =>
        {
            var written = text ?? throw new PullRequestTextMissingException();
            var teamSpace = caller.Of(context);
            await edit.HandleAsync(new EditPullRequestDescriptionCommand(new ProposalId(id), teamSpace, written.Title!, written.Body!), lifetime.ApplicationStopping);
            return PullRequestDescriptionView.Of(await prepare.HandleAsync(new PreparePullRequestDescriptionQuery(new ProposalId(id), teamSpace), context.RequestAborted));
        }).WithMetadata(new LongText("body", LongestText));
        proposals.MapGet("/{id}/preview", async (string id, HttpContext context, CallerTeamSpace caller, PreviewDeliveryUseCase preview, CancellationToken cancellation) =>
        {
            var asking = ProposalCaller.Of(context, caller);
            return DeliveryPreviewView.Of(await preview.HandleAsync(new PreviewDeliveryQuery(new ProposalId(id), asking.TeamSpace), cancellation), asking.Language);
        });
        proposals.MapGet("/{id}/checks", async (string id, HttpContext context, CallerTeamSpace caller, CheckDeliveryUseCase checks, CancellationToken cancellation) =>
        {
            var asking = ProposalCaller.Of(context, caller);
            return DeliveryVerdictView.Of(await checks.HandleAsync(new CheckDeliveryQuery(id, asking.TeamSpace), cancellation), asking.Language);
        });
        return proposals;
    }

    internal static async Task<ProposalView> Review(RetrieveProposalUseCase retrieve, ProposalId id, ProposalCaller asking, CancellationToken cancellationToken) =>
        ProposalView.Of(await retrieve.HandleAsync(new RetrieveProposalQuery(id, asking.TeamSpace), cancellationToken), asking.Language);
}
