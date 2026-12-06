using Foundry.Api.Proposals;
using Foundry.Api.Security;
using Foundry.Application.Proposal;

namespace Foundry.Api.ContractAudits;

/// <summary>
/// The corrected version of an audited contract of the caller's team space (E1.9, E1.15, Java's
/// <c>ContractCorrectionResource</c>): its preview, and its pull request opened onto the repository the contract was read
/// from, its primary source (E2.4). Nothing is written but that pull request, and only when the person opens it, holding
/// the patch her preview showed: the request names its digest (400 <c>PreviewDigestMissing</c> without one), and a
/// correction that changed since is refused. The pull request is opened in the caller's name.
/// </summary>
internal static class ContractCorrectionEndpoints
{
    public static RouteGroupBuilder MapContractCorrection(this RouteGroupBuilder api)
    {
        var correction = api.MapGroup("/audits/correction");
        correction.MapGet("/", (string? contract, HttpContext context, CallerTeamSpace caller, PreviewContractCorrectionUseCase preview) =>
        {
            var asking = ProposalCaller.Of(context, caller);
            return ContractCorrectionPreviewView.Of(preview.Preview(new PreviewContractCorrectionQuery(asking.TeamSpace, contract ?? "null", asking.Reviewer)));
        });
        correction.MapPost("/pull-request", (string? contract, string? digest, HttpContext context, CallerTeamSpace caller, OpenContractCorrectionPullRequestUseCase open) =>
        {
            var asking = ProposalCaller.Of(context, caller);
            var opened = open.Handle(new OpenContractCorrectionPullRequestCommand(asking.TeamSpace, contract ?? "null", PreviewDigestMissingException.Required(digest), asking.Reviewer));
            return TypedResults.Created(opened.Address, new OpenedPullRequestView(opened.Address.ToString(), opened.Branch.Value));
        });
        return api;
    }
}

/// <summary>The pull requests the caller's team space opened to correct or update a contract (E1.13, Java's <c>ContractChangeResource</c>), most recent first. Read only.</summary>
internal static class ContractChangeEndpoints
{
    public static RouteGroupBuilder MapContractChanges(this RouteGroupBuilder api)
    {
        api.MapGet("/contract-changes", (HttpContext context, CallerTeamSpace caller, ListContractChangesUseCase list) =>
            ContractChangesView.Of(list.Handle(new ListContractChangesQuery(caller.Of(context)))));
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
