using System.Globalization;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using static Foundry.Application.Shared.Design.ContractDeparturesViewModel;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="RetrieveContractDeparturesQuery"/> (E2.10, E2.13), Test design's <see cref="IContractDepartures"/>:
/// the divergences of that API the team space sees now that go into its contract — those a person judged the contract
/// outdated on and, in the « alert and PR » and « PR only » modes, those nobody judged yet; never an ignored one nor one
/// whose implementation was judged suspect. Each carries the values its divergence names only: a withheld value never
/// leaves Test design (§11 Données). In the « add the new operations » mode, the operations its bound flows use and the
/// contract does not document (<see cref="ContractCoverage"/>), at most <see cref="MostAdditions"/>, each
/// with its path parameters and the status most of its calls got (E2.13), and only along with a divergence that departs,
/// and on a path pattern a person confirmed or corrected (E2.12): an update nobody asked for adds nothing, and an
/// operation on a pattern only proposed is listed as left out, so that the preview says so. An API the team space sees no
/// divergence of is <see cref="DivergenceNotFoundException"/> (§11 Isolation). Reads only.
/// </summary>
public sealed class RetrieveContractDeparturesUseCase(
    IContractCoverageSources coverage,
    ITeamDivergenceSettingsGateway settings,
    IDivergenceDecisionJournalGateway journal,
    DivergenceDecisionsBound bound) : IContractDepartures
{
    /// <summary>The operations an update adds at most.</summary>
    public const int MostAdditions = 100;

    public ContractDeparturesViewModel Retrieve(RetrieveContractDeparturesQuery query)
    {
        var listed = FieldDivergenceLists.Listed(coverage, query.TeamSpaceId);
        var handling = settings.HandlingOf(query.TeamSpaceId);
        var decisions = new DivergenceDecisions(journal.Decisions(query.TeamSpaceId, bound.Most));
        var plan = Planned(query, listed, handling, decisions);
        return plan.Answer(plan.AddsOperations ? Additions(query, plan.Read) : ContractDeparturesViewModel.Additions.None());
    }

    /// <summary>
    /// The async twin of <see cref="Retrieve"/>: the same reads, awaited; the traffic is read once, for the divergences and
    /// for the coverage that measures the same copy.
    /// </summary>
    public async ValueTask<ContractDeparturesViewModel> RetrieveAsync(RetrieveContractDeparturesQuery query, CancellationToken cancellationToken)
    {
        var observed = await TrafficReads.Of(coverage).ObservedAsync(query.TeamSpaceId, cancellationToken);
        var handling = await settings.HandlingOfAsync(query.TeamSpaceId, cancellationToken);
        var decisions = new DivergenceDecisions(await journal.DecisionsAsync(query.TeamSpaceId, bound.Most, cancellationToken));
        var plan = Planned(query, FieldDivergenceLists.Listed(query.TeamSpaceId, observed), handling, decisions);
        return plan.Answer(plan.AddsOperations ? await AdditionsAsync(query, plan.Read, observed, cancellationToken) : ContractDeparturesViewModel.Additions.None());
    }

    /// <summary>What the API departs from, before the operations an update adds are measured: refused when its divergences are none.</summary>
    private static Plan Planned(RetrieveContractDeparturesQuery query, FieldDivergenceListViewModel listed, DivergenceHandling handling, DivergenceDecisions decisions)
    {
        var api = query.Api;
        var apiDivergences = FollowedDivergenceViews.Of(listed, new DivergenceFollowUps(handling, decisions)).Of(api);
        var read = apiDivergences.Count != 0 ? apiDivergences[0].Api : throw new DivergenceNotFoundException(api.DisplayName());
        var departures = apiDivergences
            .Where(divergence => divergence.FollowUp.Departs(divergence.Choice()))
            .Select(Departure)
            .ToValueList();
        return new Plan(read, handling.Policy.Update, departures);
    }

    private sealed record Plan(FieldDivergenceListViewModel.ApiDivergences Read, ContractUpdateMode Update, ValueList<DepartureView> Departures)
    {
        /// <summary>The « add the new operations » mode adds operations, and only along with a divergence that departs.</summary>
        internal bool AddsOperations => Update.AddsOperations() && Departures.Count != 0;

        internal ContractDeparturesViewModel Answer(ContractDeparturesViewModel.Additions additions) =>
            new(Read.Source, Read.Artifact, Update.Identifier(), Departures, additions);
    }

    /// <summary>
    /// The coverage of that API only, which measures the copy its divergences were read on: both read the repository's
    /// copy first and keep one per API.
    /// </summary>
    private ContractDeparturesViewModel.Additions Additions(
        RetrieveContractDeparturesQuery query, FieldDivergenceListViewModel.ApiDivergences read)
    {
        var patterns = new Lazy<Func<ObservedPath, DecidedPattern>>(
            () => PathPatternCatalogs.Decided(
                coverage.Contracts, coverage.Read, coverage.Paths, coverage.Dictionaries, coverage.Decisions, query.TeamSpaceId));
        return Added(ContractCoverage
            .Measure(
                new MeasureContractCoverageQuery(query.TeamSpaceId, ApiIdentity.Of(read.ApiName, read.ApiVersion)),
                coverage,
                path => patterns.Value(path)));
    }

    /// <summary>
    /// The async twin of <see cref="Additions"/>: the patterns of the paths are read only when a bound call matches no
    /// operation (<see cref="DeferredPatterns"/>), the coverage measured again with them.
    /// </summary>
    private async ValueTask<ContractDeparturesViewModel.Additions> AdditionsAsync(
        RetrieveContractDeparturesQuery query, FieldDivergenceListViewModel.ApiDivergences read, TrafficCalls.Observed observed,
        CancellationToken cancellationToken)
    {
        var only = new MeasureContractCoverageQuery(query.TeamSpaceId, ApiIdentity.Of(read.ApiName, read.ApiVersion));
        var window = await coverage.WindowAsync(query.TeamSpaceId, cancellationToken);
        var patterns = new DeferredPatterns();
        var measured = ContractCoverage.Measure(only, observed, window, coverage.QueryKeysOf, patterns.Pending);
        if (patterns.Needed)
        {
            await patterns.LoadAsync(PathReads.Of(coverage).DecidedAsync(query.TeamSpaceId, cancellationToken));
            measured = ContractCoverage.Measure(only, observed, window, coverage.QueryKeysOf, patterns.Loaded);
        }

        return Added(measured);
    }

    private static ContractDeparturesViewModel.Additions Added(ContractCoverage.MeasuredCoverage measured)
    {
        var undocumented = measured.Apis.SelectMany(api => api.Undocumented()).ToList();
        return new ContractDeparturesViewModel.Additions(
            Views(undocumented.Where(operation => !operation.Operation.PatternOnlyProposed)),
            Views(undocumented.Where(operation => operation.Operation.PatternOnlyProposed)));
    }

    private static ValueList<AdditionView> Views(IEnumerable<UndocumentedOperation> operations) =>
        operations.Take(MostAdditions)
            .Select(operation => new AdditionView(
                operation.Operation.Operation.Method,
                operation.Operation.Operation.Pattern.Text(),
                [.. operation.Operation.Operation.Pattern.NamedSegments().Select(segment => segment.Name.Value)],
                operation.Statuses.MostFrequent().ToString(CultureInfo.InvariantCulture)))
            .ToValueList();

    private static DepartureView Departure(FollowedDivergenceViews.FollowedDivergence divergence)
    {
        var reference = divergence.Reference;
        return new DepartureView(
            reference.Operation, reference.Part, reference.Location, reference.Field, reference.Rule,
            [.. divergence.Divergence.Values.Select(value => value.Value)]);
    }
}
