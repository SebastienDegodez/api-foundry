using Foundry.Api.ContractAudits;
using Foundry.Api.Proposals;
using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Traffic;

/// <summary>
/// The field-level divergences between each contract of the caller's team space and its traffic (E2.9, E2.11;
/// <c>GET /api/traffic/divergences</c>) and their follow-up (E2.6, E2.10, E2.13; divergence detail zone 5 « Who is
/// right? » and Settings zone 2): each divergence with its treatment, alert and pull request by the team's mode and rules;
/// the caller's decision, journaled under their name; the Microcks test of an operation proposed, never run; and the pull
/// request that updates a contract to its traffic, previewed then opened by the caller. Translates the request into the
/// use cases' inputs; the rules live in Test design, Contract governance and Proposal and decision.
/// </summary>
internal static class DivergenceEndpoints
{
    public static RouteGroupBuilder MapDivergences(this RouteGroupBuilder api)
    {
        var divergences = api.MapGroup("/traffic/divergences");
        divergences.MapGet("", async (HttpContext context, CallerTeamSpace caller, ListFieldDivergencesUseCase list, CancellationToken cancellation) =>
            await list.HandleAsync(new ListFieldDivergencesQuery(caller.Of(context)), cancellation));
        divergences.MapGet("/follow-ups", async (HttpContext context, CallerTeamSpace caller, ListDivergenceFollowUpsUseCase followUps, CancellationToken cancellation) =>
            FollowUpsView.Of(await followUps.HandleAsync(new ListDivergenceFollowUpsQuery(caller.Of(context)), cancellation)));
        divergences.MapPost("/decisions", async (DivergenceDecisionRequest? request, HttpContext context, CallerTeamSpace caller, DecideDivergenceUseCase decide,
            ReadDivergenceFollowUpUseCase readFollowUp, IHostApplicationLifetime lifetime) =>
        {
            MalformedRequestException.RequireNamed(("apiName", request?.ApiName), ("apiVersion", request?.ApiVersion), ("operation", request?.Operation), ("part", request?.Part),
                ("location", request?.Location), ("field", request?.Field), ("rule", request?.Rule), ("choice", request?.Choice));
            var named = request!;
            var asking = ProposalCaller.Of(context, caller);
            var divergence = new DivergenceId(named.ApiName!, named.ApiVersion!, named.Operation!, named.Part!, named.Location!, named.Field!, named.Rule!);
            await decide.HandleAsync(new DecideDivergenceCommand(asking.TeamSpace, divergence, named.Choice!, new Decider(asking.Reviewer.Name)), lifetime.ApplicationStopping);
            return FollowUpView.Of(await readFollowUp.HandleAsync(new ReadDivergenceFollowUpQuery(asking.TeamSpace, divergence), context.RequestAborted));
        });
        divergences.MapGet("/test-proposal", async (string? api, string? version, string? operation, HttpContext context, CallerTeamSpace caller,
            ProposeMicrocksTestUseCase propose, CancellationToken cancellation) =>
            await propose.HandleAsync(new ProposeMicrocksTestQuery(caller.Of(context), Api(api, version), new OperationKey(MalformedRequestException.Required(operation, "operation"))), cancellation));
        divergences.MapGet("/contract-update", async (string? api, string? version, HttpContext context, CallerTeamSpace caller, PreviewContractUpdateUseCase preview, CancellationToken cancellation) =>
        {
            var asking = ProposalCaller.Of(context, caller);
            return ContractUpdatePreviewView.Of(await preview.PreviewAsync(new PreviewContractUpdateQuery(asking.TeamSpace, Api(api, version), asking.Reviewer), cancellation));
        });
        divergences.MapPost("/contract-update/pull-request", async (string? api, string? version, string? digest, HttpContext context, CallerTeamSpace caller,
            IServiceProvider services, IHostApplicationLifetime lifetime) =>
        {
            var asking = ProposalCaller.Of(context, caller);
            var identity = Api(api, version);
            var previewed = PreviewDigestMissingException.Required(digest);
            var id = new ContractUpdateId(identity, previewed);
            await services.GetRequiredService<OpenContractUpdatePullRequestUseCase>()
                .HandleAsync(new OpenContractUpdatePullRequestCommand(asking.TeamSpace, id, asking.Reviewer), lifetime.ApplicationStopping);
            var opened = await services.GetRequiredService<RetrieveOpenedContractUpdateUseCase>()
                .HandleAsync(new RetrieveOpenedContractUpdateQuery(asking.TeamSpace, id), context.RequestAborted);
            return TypedResults.Created(opened.Address, new OpenedPullRequestView(opened.Address.ToString(), opened.Branch.Value));
        }).TakesAnIdempotencyKey();
        return api;
    }

    /// <summary>The API a query names: <c>MalformedRequest</c> naming <c>api</c> or <c>version</c> when it leaves it out.</summary>
    private static ApiIdentity Api(string? name, string? version)
    {
        MalformedRequestException.RequireGiven(("api", name), ("version", version));
        return ApiIdentity.Of(name!, version!);
    }
}

/// <summary>
/// A decision on one divergence, as the divergence detail sends it: the divergence as listed (its API, operation, part,
/// location, field and rule) and the choice, <c>contract-outdated</c>, <c>implementation-suspect</c> or
/// <c>rule-ignored</c> (E2.10).
/// </summary>
internal sealed record DivergenceDecisionRequest(
    string? ApiName, string? ApiVersion, string? Operation, string? Part, string? Location, string? Field, string? Rule, string? Choice);

/// <summary>
/// One divergence's follow-up: the divergence, its treatment, whether it alerts, its pull request, whether it awaits a
/// decision, the choice, who decided and when (an <c>Instant</c>), or <c>null</c>.
/// </summary>
internal sealed record FollowUpView(
    DivergenceId Divergence, string Treatment, bool Alert, string PullRequest, bool AwaitsDecision, string Choice, string? Decider, string? DecidedAt)
{
    public static FollowUpView Of(FollowUpViewModel followUp) => new(followUp.Divergence, followUp.Treatment, followUp.Alert, followUp.PullRequest,
        followUp.AwaitsDecision, followUp.Choice, followUp.Decider, followUp.DecidedAt is { } at ? DecisionHistoryView.InstantText(at) : null);
}

/// <summary>The follow-up of the team's divergences.</summary>
internal sealed record FollowUpsView(
    string Mode,
    string Update,
    IReadOnlyList<DivergenceFollowUpsViewModel.RuleTreatmentView> Rules,
    IReadOnlyList<DivergenceFollowUpsViewModel.ApiModeView> Apis,
    IReadOnlyList<FollowUpView> FollowUps,
    int Alerts)
{
    public static FollowUpsView Of(DivergenceFollowUpsViewModel followUps) => new(followUps.Mode, followUps.Update, followUps.Rules, followUps.Apis,
        [.. followUps.FollowUps.Select(FollowUpView.Of)], followUps.Alerts);
}

/// <summary>
/// The preview of a contract updated to its traffic: each diff line's kind by its constant's name (<c>ADDED</c>,
/// <c>REMOVED</c>, <c>UNCHANGED</c>).
/// </summary>
internal sealed record ContractUpdatePreviewView(
    string Contract,
    string ApiName,
    string ApiVersion,
    string Source,
    string Path,
    ContractCorrectionPreviewViewModel.TargetViewModel Target,
    bool Deliverable,
    string Branch,
    int AddedLines,
    int RemovedLines,
    IReadOnlyList<ContractUpdatePreviewView.CorrectionLineView> Diff,
    IReadOnlyList<Foundry.Application.Proposal.CorrectionFinding> Corrections,
    long Corrected,
    string Title,
    string Body,
    string Revised,
    string Digest,
    Foundry.Application.Proposal.ProposedCompatibility Compatibility,
    DeliveryVerdict Checks)
{
    /// <summary>One line of the diff: its kind and its text.</summary>
    internal sealed record CorrectionLineView(string Kind, string Text);

    public static ContractUpdatePreviewView Of(ContractCorrectionPreviewViewModel preview) => new(preview.Contract, preview.ApiName, preview.ApiVersion,
        preview.Source, preview.Path, preview.Target, preview.Deliverable, preview.Branch, preview.AddedLines, preview.RemovedLines,
        [.. preview.Diff.Select(line => new CorrectionLineView(EnumText.Upper(line.Kind), line.Text))], preview.Corrections, preview.Corrected, preview.Title,
        preview.Body, preview.Revised, preview.Digest, preview.Compatibility, preview.Checks);
}
