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
    public static RouteGroupBuilder MapProposalReview(this RouteGroupBuilder proposals)
    {
        proposals.MapGet("/{id}", (string id, HttpContext context, CallerTeamSpace caller, RetrieveProposalUseCase retrieve) =>
            Review(retrieve, new ProposalId(id), ProposalCaller.Of(context, caller)));
        proposals.MapPost("/{id}/items/accept", (string id, ItemDecision? decision, HttpContext context, CallerTeamSpace caller, AcceptItemUseCase accept, RetrieveProposalUseCase retrieve) =>
        {
            var asking = ProposalCaller.Of(context, caller);
            accept.Handle(new AcceptItemCommand(new ProposalId(id), asking.TeamSpace, ItemDecision.KeyOf(decision), asking.Reviewer));
            return Review(retrieve, new ProposalId(id), asking);
        });
        proposals.MapPost("/{id}/items/reject", (string id, ItemDecision? decision, HttpContext context, CallerTeamSpace caller, RejectItemUseCase reject, RetrieveProposalUseCase retrieve) =>
        {
            var asking = ProposalCaller.Of(context, caller);
            reject.Handle(new RejectItemCommand(new ProposalId(id), asking.TeamSpace, ItemDecision.KeyOf(decision), asking.Reviewer, decision!.DecisionReason()));
            return Review(retrieve, new ProposalId(id), asking);
        });
        proposals.MapPost("/{id}/items/cancel-acceptance", (string id, ItemDecision? decision, HttpContext context, CallerTeamSpace caller,
            CancelAutomaticAcceptanceUseCase cancel, RetrieveProposalUseCase retrieve, RetrieveWithdrawalUseCase withdrawals) =>
        {
            var asking = ProposalCaller.Of(context, caller);
            var withdrawalId = new ProposalId(Guid.NewGuid().ToString());
            cancel.Handle(new CancelAutomaticAcceptanceCommand(new ProposalId(id), asking.TeamSpace, ItemDecision.KeyOf(decision), asking.Reviewer,
                withdrawalId));
            var withdrawal = withdrawals.Handle(new RetrieveWithdrawalQuery(asking.TeamSpace, withdrawalId));
            return new CancellationView(Review(retrieve, new ProposalId(id), asking), withdrawal?.Value);
        });
        proposals.MapPost("/{id}/items/correct", async (string id, ItemCorrection? correction, HttpContext context, CallerTeamSpace caller, CorrectItemUseCase correct, RetrieveProposalUseCase retrieve) =>
        {
            var asking = ProposalCaller.Of(context, caller);
            var corrected = ItemCorrection.Of(correction);
            await correct.HandleAsync(new CorrectItemCommand(new ProposalId(id), asking.TeamSpace, ItemDecision.KeyOf(correction!.Item()), asking.Reviewer, corrected), context.RequestAborted);
            return Review(retrieve, new ProposalId(id), asking);
        });
        proposals.MapPost("/{id}/approval", (string id, HttpContext context, CallerTeamSpace caller, ApproveProposalUseCase approve, RetrieveProposalUseCase retrieve) =>
        {
            var asking = ProposalCaller.Of(context, caller);
            approve.Handle(new ApproveProposalCommand(new ProposalId(id), asking.TeamSpace));
            return Review(retrieve, new ProposalId(id), asking);
        });
        proposals.MapGet("/{id}/archive", (string id, HttpContext context, CallerTeamSpace caller, DownloadExamplesArchiveUseCase download) =>
        {
            var archive = download.Handle(new DownloadExamplesArchiveQuery(new ProposalId(id), caller.Of(context)));
            context.Response.Headers.ContentDisposition = "attachment; filename=\"" + archive.ArchiveName.Value + "\"";
            return Results.Bytes(archive.Content, "application/zip");
        });
        proposals.MapGet("/{id}/pull-request-description", (string id, HttpContext context, CallerTeamSpace caller, PreparePullRequestDescriptionUseCase prepare) =>
            PullRequestDescriptionView.Of(prepare.Handle(new PreparePullRequestDescriptionQuery(new ProposalId(id), caller.Of(context)))));
        proposals.MapPut("/{id}/pull-request-description", (string id, PullRequestTextInput? text, HttpContext context, CallerTeamSpace caller,
            EditPullRequestDescriptionUseCase edit, PreparePullRequestDescriptionUseCase prepare) =>
        {
            var written = text ?? throw new PullRequestTextMissingException();
            var teamSpace = caller.Of(context);
            edit.Handle(new EditPullRequestDescriptionCommand(new ProposalId(id), teamSpace, written.Title!, written.Body!));
            return PullRequestDescriptionView.Of(prepare.Handle(new PreparePullRequestDescriptionQuery(new ProposalId(id), teamSpace)));
        });
        proposals.MapGet("/{id}/preview", (string id, HttpContext context, CallerTeamSpace caller, PreviewDeliveryUseCase preview) =>
        {
            var asking = ProposalCaller.Of(context, caller);
            return DeliveryPreviewView.Of(preview.Handle(new PreviewDeliveryQuery(new ProposalId(id), asking.TeamSpace)), asking.Language);
        });
        proposals.MapGet("/{id}/checks", (string id, HttpContext context, CallerTeamSpace caller, CheckDeliveryUseCase checks) =>
        {
            var asking = ProposalCaller.Of(context, caller);
            return DeliveryVerdictView.Of(checks.Handle(new CheckDeliveryQuery(id, asking.TeamSpace)), asking.Language);
        });
        return proposals;
    }

    internal static ProposalView Review(RetrieveProposalUseCase retrieve, ProposalId id, ProposalCaller asking) =>
        ProposalView.Of(retrieve.Handle(new RetrieveProposalQuery(id, asking.TeamSpace)), asking.Language);
}
