using Foundry.Api.Security;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Design;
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
        api.MapGet("/proposals/open", (HttpContext context, CallerTeamSpace caller, SummarizeOpenProposalsUseCase summarize) =>
            OpenProposalsSummary.Of(summarize.Handle(new SummarizeOpenProposalsQuery(caller.Of(context)))));
        api.MapGet("/decisions", (string? proposal, HttpContext context, CallerTeamSpace caller, ListDecisionsUseCase decisions, ITeamAcceptanceRules rules) =>
        {
            var teamSpace = caller.Of(context);
            return DecisionHistoryView.Of(
                decisions.Handle(new ListDecisionsQuery(teamSpace, string.IsNullOrWhiteSpace(proposal) ? null : new ProposalId(proposal))),
                rules.Of(teamSpace));
        });
        api.MapGet("/delivered-examples", (HttpContext context, CallerTeamSpace caller, ListDeliveredExamplesUseCase deliveredExamples) =>
            DeliveredExamplesView.Of(deliveredExamples.Handle(new ListDeliveredExamplesQuery(caller.Of(context)))));
        api.MapGet("/proposals/{id}/coverage", async (string id, HttpContext context, CallerTeamSpace caller, RetrieveSourceContractUseCase sourceContract,
            InspectContractUseCase inspect, ReportOperationCoverageUseCase operationCoverage, ReportScenarioTracesUseCase scenarioTraces,
            ReportTransitionCoverageUseCase transitionCoverage, CancellationToken cancellation) =>
        {
            var teamSpace = caller.Of(context);
            var proposal = new ProposalId(id);
            var source = sourceContract.Handle(new RetrieveSourceContractQuery(proposal, teamSpace)) is { } contract
                ? new ContractDocument(contract.Path.Value, contract.Content.Value)
                : null;
            var operations = source is null ? [] : (await inspect.HandleAsync(new InspectContractQuery(source), cancellation)).Operations;
            return CoverageView.Of(
                operationCoverage.Handle(new ReportOperationCoverageQuery(proposal, teamSpace, operations)),
                scenarioTraces.Handle(new ReportScenarioTracesQuery(proposal, teamSpace)),
                source is null ? TransitionCoverage.None() : transitionCoverage.Report(new ReportTransitionCoverageQuery(teamSpace, source)));
        });
        return api;
    }
}
