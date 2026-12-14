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
        var api = query.Api;
        var listed = FieldDivergenceLists.Listed(coverage, query.TeamSpaceId);
        var handling = settings.HandlingOf(query.TeamSpaceId);
        var decisions = new DivergenceDecisions(journal.Decisions(query.TeamSpaceId, bound.Most));
        var team = FollowedDivergenceViews.Of(listed, new DivergenceFollowUps(handling, decisions));
        var apiDivergences = team.Of(api);
        var read = apiDivergences.Count != 0 ? apiDivergences[0].Api : throw new DivergenceNotFoundException(api.DisplayName());
        var update = handling.Policy.Update;
        var departures = apiDivergences
            .Where(divergence => divergence.FollowUp.Departs(divergence.Choice()))
            .Select(Departure)
            .ToValueList();
        return new ContractDeparturesViewModel(
            read.Source,
            read.Artifact,
            update.Identifier(),
            departures,
            update.AddsOperations() && departures.Count != 0 ? Additions(query, read) : ContractDeparturesViewModel.Additions.None());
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
        var undocumented = ContractCoverage
            .Measure(
                new MeasureContractCoverageQuery(query.TeamSpaceId, ApiIdentity.Of(read.ApiName, read.ApiVersion)),
                coverage,
                path => patterns.Value(path))
            .Apis
            .SelectMany(api => api.Undocumented())
            .ToList();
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
