using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;

namespace Foundry.Api.Proposals;

/// <summary>
/// The overview of the team space's proposals: what waits for a decision (<c>GET /api/proposals/open</c>), the decision
/// journal, filtered on one proposal with <c>?proposal=&lt;id&gt;</c> (<c>GET /api/decisions</c>), the delivered examples
/// journal (<c>GET /api/delivered-examples</c>, FR-104), and the coverage of one proposal before delivery
/// (<c>GET /api/proposals/{id}/coverage</c>), which chains the queries the CLI chains for its report, so both show the
/// same figures.
/// </summary>
internal static class OverviewEndpoints
{
    public static RouteGroupBuilder MapProposalOverview(this RouteGroupBuilder api)
    {
        api.MapGet("/proposals/open", async (HttpContext context, CallerTeamSpace caller, SummarizeOpenProposalsUseCase summarize, CancellationToken cancellation) =>
            OpenProposalsSummary.Of(await summarize.HandleAsync(new SummarizeOpenProposalsQuery(caller.Of(context)), cancellation)));
        api.MapGet("/decisions", async (string? proposal, Paging paging, HttpContext context, CallerTeamSpace caller, ListDecisionsUseCase decisions, ITeamAcceptanceRules rules,
            CancellationToken cancellation) =>
        {
            var teamSpace = caller.Of(context);
            return paging.Of(DecisionHistoryView.Of(
                await decisions.HandleAsync(new ListDecisionsQuery(teamSpace, string.IsNullOrWhiteSpace(proposal) ? null : new ProposalId(proposal)), cancellation),
                await rules.OfAsync(teamSpace, cancellation)), answer => answer.Entries, (answer, rows) => answer with { Entries = rows });
        });
        api.MapGet("/delivered-examples", async (Paging paging, HttpContext context, CallerTeamSpace caller, ListDeliveredExamplesUseCase deliveredExamples, CancellationToken cancellation) =>
            DeliveredExamplesView.Of(await deliveredExamples.HandleAsync(new ListDeliveredExamplesQuery(caller.Of(context)), cancellation), paging));
        api.MapGet("/proposals/{id}/coverage", async (string id, HttpContext context, CallerTeamSpace caller, [AsParameters] CoverageUseCases use, CancellationToken cancellation) =>
        {
            var teamSpace = caller.Of(context);
            var proposal = new ProposalId(id);
            var source = await use.SourceContract.HandleAsync(new RetrieveSourceContractQuery(proposal, teamSpace), cancellation) is { } contract
                ? new ContractDocument(contract.Path.Value, contract.Content.Value)
                : null;
            var operations = source is null ? [] : (await use.Inspect.HandleAsync(new InspectContractQuery(source), cancellation)).Operations;
            return CoverageView.Of(
                await use.OperationCoverage.HandleAsync(new ReportOperationCoverageQuery(proposal, teamSpace, operations), cancellation),
                await use.ScenarioTraces.HandleAsync(new ReportScenarioTracesQuery(proposal, teamSpace), cancellation),
                source is null ? TransitionCoverage.None() : await use.TransitionCoverage.ReportAsync(new ReportTransitionCoverageQuery(teamSpace, source), cancellation));
        });
        return api;
    }
}

/// <summary>The use cases the coverage of a proposal goes through, bound together to keep the endpoint's parameters few.</summary>
internal sealed record CoverageUseCases(RetrieveSourceContractUseCase SourceContract, InspectContractUseCase Inspect, ReportOperationCoverageUseCase OperationCoverage,
    ReportScenarioTracesUseCase ScenarioTraces, ReportTransitionCoverageUseCase TransitionCoverage);
