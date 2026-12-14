using Foundry.Api.Proposals;
using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Design;
using Foundry.Domain.Design;

namespace Foundry.Api.Traffic;

/// <summary>
/// The path patterns of the caller's team space (E2.8, E2.12; zone 2 of the Sources screen): read, confirmed or corrected
/// by the caller, who is the decider of the journal (<c>/api/traffic/path-patterns</c>); and the coverage of each of its
/// contracts by its traffic, in both directions (E2.18; zone 3 of Contract vs traffic, zone 6 of the Overview,
/// <c>GET /api/traffic/coverage</c>). Translates the request into the use cases' inputs; the rules live in Test design.
/// </summary>
internal static class PathPatternEndpoints
{
    public static RouteGroupBuilder MapPathPatterns(this RouteGroupBuilder api)
    {
        var patterns = api.MapGroup("/traffic/path-patterns");
        patterns.MapGet("", async (HttpContext context, CallerTeamSpace caller, ListPathPatternsUseCase list, CancellationToken cancellation) =>
            PathPatternsView.Of(await list.ListAsync(caller.Of(context), cancellation)));
        patterns.MapPost("/confirmation", async (PathPatternRequest? request, HttpContext context, CallerTeamSpace caller, ConfirmPathPatternUseCase confirm,
            ListPathPatternsUseCase list, IHostApplicationLifetime lifetime) =>
        {
            MalformedRequestException.RequireNamed(("pattern", request?.Pattern));
            var asking = ProposalCaller.Of(context, caller);
            await confirm.HandleAsync(new ConfirmPathPatternCommand(asking.TeamSpace, new PathPatternId(request!.Pattern!), new Decider(asking.Reviewer.Name)), lifetime.ApplicationStopping);
            return PathPatternsView.Of(await list.ListAsync(asking.TeamSpace, context.RequestAborted));
        });
        patterns.MapPost("/correction", async (PathPatternRequest? request, HttpContext context, CallerTeamSpace caller, CorrectPathPatternUseCase correct,
            ListPathPatternsUseCase list, IHostApplicationLifetime lifetime) =>
        {
            MalformedRequestException.RequireNamed(("pattern", request?.Pattern), ("corrected", request?.Corrected));
            var asking = ProposalCaller.Of(context, caller);
            await correct.HandleAsync(new CorrectPathPatternCommand(asking.TeamSpace, new PathPatternId(request!.Pattern!), request.Corrected!.Trim(), new Decider(asking.Reviewer.Name)), lifetime.ApplicationStopping);
            return PathPatternsView.Of(await list.ListAsync(asking.TeamSpace, context.RequestAborted));
        });
        api.MapGet("/traffic/coverage", async (HttpContext context, CallerTeamSpace caller, MeasureContractCoverageUseCase measure, CancellationToken cancellation) =>
            await measure.HandleAsync(new MeasureContractCoverageQuery(caller.Of(context)), cancellation));
        return api;
    }
}

/// <summary>A decision on a path pattern: the pattern as listed and, for a correction, the pattern it should be (E2.12).</summary>
internal sealed record PathPatternRequest(string? Pattern, string? Corrected);

/// <summary>
/// The path patterns of the caller's team space (E2.8, E2.12): the algorithm that named them, each pattern with its
/// parameters and where their names come from, its status, its calls and the first paths it holds; how many patterns were
/// not listed; the contract sources that did not answer (<c>microcks</c>, <c>git</c>); the journal of the team space's
/// path decisions, most recent first.
/// </summary>
internal sealed record PathPatternsView(
    string Algorithm,
    IReadOnlyList<PathPatternsView.PathPatternView> Patterns,
    int Hidden,
    IReadOnlyList<string> Unreached,
    IReadOnlyList<PathPatternsView.PathDecisionView> Decisions)
{
    /// <summary>One pattern: <c>proposed</c>, <c>confirmed</c> or <c>corrected</c>.</summary>
    internal sealed record PathPatternView(string Pattern, string Status, int Calls, IReadOnlyList<string> Observed, IReadOnlyList<PathParameterView> Parameters);

    /// <summary>One parameter: its name and its origin, <c>contract</c>, <c>dictionary</c>, <c>previous-segment</c> or <c>person</c>, with what tells it.</summary>
    internal sealed record PathParameterView(string Name, string Origin, string Detail);

    /// <summary>One decision: <c>confirmed</c> or <c>corrected</c>, by whom and when.</summary>
    internal sealed record PathDecisionView(string Decision, string Pattern, string? Corrected, string Decider, string DecidedAt);

    public static PathPatternsView Of(PathPatternListViewModel list) => new(
        list.Algorithm.Text(),
        [.. list.Patterns.Select(observed => new PathPatternView(observed.Pattern.Text(), EnumText.Kebab(observed.Status), observed.Calls, observed.Observed,
            [.. observed.Pattern.NamedSegments().Select(named => new PathParameterView(named.Name.Value, EnumText.Kebab(named.Origin.Source), named.Origin.Detail))]))],
        list.Hidden,
        list.Unreached,
        [.. list.Decisions.Select(Decided)]);

    // Stryker disable once String : exception message of a decision kind this version cannot list, unreachable, never answered
    private static InvalidOperationException UnknownDecision() => new("a path decision this version does not know");

    private static PathDecisionView Decided(PathPatternDecided decided)
    {
        var decider = decided.Stamp.Decider.Name;
        var at = DecisionHistoryView.InstantText(decided.Stamp.DecidedAt);
        return decided.Decision switch
        {
            PathCorrection correction => new PathDecisionView("corrected", correction.Proposed.Text(), correction.Corrected.Text(), decider, at),
            PathConfirmation confirmation => new PathDecisionView("confirmed", confirmation.Pattern.Text(), null, decider, at),
            _ => throw UnknownDecision(),
        };
    }
}
