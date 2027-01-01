using Foundry.Api.Proposals;
using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Proposal;

namespace Foundry.Api.ContractAudits;

/// <summary>
/// The corrected version of an audited contract of the caller's team space (E1.9, E1.15): its preview, and its pull
/// request opened onto the repository the contract was read from, its primary source (E2.4). Nothing is written but that
/// pull request, and only when the person opens it, holding the patch her preview showed: the request names its digest
/// (400 <c>PreviewDigestMissing</c> without one), and a correction that changed since is refused. The pull request is
/// opened in the caller's name.
/// </summary>
internal static class ContractCorrectionEndpoints
{
    public static RouteGroupBuilder MapContractCorrection(this RouteGroupBuilder api)
    {
        var correction = api.MapGroup("/audits/correction");
        correction.MapGet("", async (string? contract, HttpContext context, CallerTeamSpace caller, PreviewContractCorrectionUseCase preview, CancellationToken cancellation) =>
        {
            var asking = ProposalCaller.Of(context, caller);
            return ContractCorrectionPreviewView.Of(await preview.PreviewAsync(new PreviewContractCorrectionQuery(asking.TeamSpace, MalformedRequestException.Required(contract, "contract"), asking.Reviewer), cancellation));
        });
        correction.MapPost("/pull-request", async (string? contract, string? digest, HttpContext context, CallerTeamSpace caller, OpenContractCorrectionPullRequestUseCase open,
            RetrieveOpenedContractCorrectionUseCase retrieve, IHostApplicationLifetime lifetime) =>
        {
            var asking = ProposalCaller.Of(context, caller);
            var id = new ContractCorrectionId(MalformedRequestException.Required(contract, "contract"), PreviewDigestMissingException.Required(digest));
            await open.HandleAsync(new OpenContractCorrectionPullRequestCommand(asking.TeamSpace, id, asking.Reviewer), lifetime.ApplicationStopping);
            var opened = await retrieve.HandleAsync(new RetrieveOpenedContractCorrectionQuery(asking.TeamSpace, id), context.RequestAborted);
            return TypedResults.Created(opened.Address, OpenedPullRequestView.Of(opened));
        }).TakesAnIdempotencyKey();
        return api;
    }
}

/// <summary>The pull requests the caller's team space opened to correct or update a contract (E1.13), most recent first. Read only.</summary>
internal static class ContractChangeEndpoints
{
    public static RouteGroupBuilder MapContractChanges(this RouteGroupBuilder api)
    {
        api.MapGet("/contract-changes", async (Paging paging, HttpContext context, CallerTeamSpace caller, ListContractChangesUseCase list, CancellationToken cancellation) =>
            paging.Of(ContractChangesView.Of(await list.HandleAsync(new ListContractChangesQuery(caller.Of(context)), cancellation)), answer => answer.Changes, (answer, rows) => answer with { Changes = rows }));
        return api;
    }
}

/// <summary>
/// Refusal of a correction pull request whose request names no digest of the preview it opens (E1.9, E1.15, principle
/// 1): a malformed request (400), never an outdated preview.
/// </summary>
internal sealed class PreviewDigestMissingException() : Exception(Reason)
{
    public const string Reason = "PreviewDigestMissing";

    /// <summary>The digest the request names, refused when it names none.</summary>
    public static string Required(string? digest) =>
        string.IsNullOrWhiteSpace(digest) ? throw new PreviewDigestMissingException() : digest;
}
