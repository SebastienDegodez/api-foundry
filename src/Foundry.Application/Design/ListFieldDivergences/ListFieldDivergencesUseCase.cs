using Foundry.Application.Shared.Traffic;
using Foundry.Application.Traffic.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using static Foundry.Application.Design.FieldDivergenceListViewModel;

namespace Foundry.Application.Design;

/// <summary>
/// Each contract the team space owns or shares (E2.9, E2.10, E2.11; §11 Isolation, API ownership rule), an API in both
/// sources being one, its repository's first, compared field by field with the calls <see cref="TrafficCalls"/> gives it:
/// those of the flows bound to it and the HAR calls its paths match, never those of an unmatched flow nor those exported
/// without a service (E2.4, E2.12). Another team's
/// API is never listed; a call whose reading fails is counted unread and a contract whose comparison fails otherwise is
/// left out, never failing the list (§11 Données). Computed when read, from the traffic kept: no score, no verdict
/// (principle 7). The ports are read here; <see cref="FieldDivergences"/> holds the comparison, from plain values.
/// </summary>
public sealed class ListFieldDivergencesUseCase(
    TrafficFlows flows, IObservedExchanges observedExchanges, IPathDecisionJournalGateway pathDecisions)
{
    private static readonly ValueList<RuleView> Catalogue = DivergenceRule.Values
        .Select(rule => new RuleView(rule.Identifier(), rule.Impact.Identifier(), rule.Level.Identifier()))
        .ToValueList();

    private readonly TrafficCalls calls = new(flows, observedExchanges, pathDecisions);

    public FieldDivergenceListViewModel Handle(ListFieldDivergencesQuery query)
    {
        var teamSpaceId = query.TeamSpaceId;
        var observed = calls.Of(teamSpaceId);
        var divergences = new FieldDivergences(
            teamSpaceId,
            [.. observed.Read.Contracts.Select(Contract)],
            [.. observed.Exchanges.Select(Flow)],
            observed.Decisions);
        var apis = divergences.Apis.Select(Listed).OfType<ApiDivergences>().ToValueList();
        return new FieldDivergenceListViewModel(DivergenceRule.Algorithm.Text(), Catalogue, apis, observed.Read.Unreached);
    }

    private static FieldContract Contract(TeamRestContracts.ReadContract contract) =>
        new(new ReadOrigin(contract.Source, contract.Document), new OwnedContract(contract.Owner, contract.Contract));

    private static FlowCall Flow(TrafficCalls.FlowExchange exchange) =>
        new(new ExchangeReach(exchange.Api, exchange.Recorded()), Readable(exchange.Exchange));

    /// <summary>The comparison of an exchange as a contract reads it; none when it cannot be read: its contracts leave it out.</summary>
    private static ComparedCall? Readable(ObservedExchange exchange)
    {
        try
        {
            return TrafficCalls.Compared(exchange);
        }
        catch (Exception unreadable) when (unreadable is not OutOfMemoryException)
        // Stryker disable once Block : Stryker ends the mutated method with return default, the null this block returns
        {
            return null;
        }
    }

    private static ApiDivergences? Listed(ApiFieldDivergences found)
    {
        try
        {
            return ApiView(found);
        }
        catch (Exception failed) when (failed is not OutOfMemoryException)
        // Stryker disable once Block : Stryker ends the mutated method with return default, the null this block returns
        {
            return null;
        }
    }

    private static ApiDivergences ApiView(ApiFieldDivergences found)
    {
        var api = found.Contract.Owned.Contract.Api;
        return new ApiDivergences(
            api.Name.Value,
            api.Version.Value,
            found.Contract.Origin.Source,
            found.Contract.Origin.Document.Name,
            [.. found.Divergences.Operations.Select(Operation)]);
    }

    private static OperationDivergences Operation(DivergentOperation operation)
    {
        var tally = operation.Tally;
        return new OperationDivergences(
            operation.Operation.Value,
            tally.Calls(),
            tally.Impact().Identifier(),
            [.. tally.Divergences().Select(divergence => View(divergence, tally.Of(divergence)))],
            tally.Unlisted(),
            tally.UnreadCalls(),
            tally.UnnamedFields());
    }

    private static DivergenceView View(ListedDivergence divergence, int of)
    {
        var key = divergence.Key;
        var rule = key.Rule;
        var tally = divergence.Tally;
        return new DivergenceView(
            key.Place.Part,
            key.Place.Field.Location.Identifier(),
            key.Place.Field.Path(),
            rule.Identifier(),
            rule.Impact.Identifier(),
            rule.Level.Identifier(),
            tally.Calls(),
            of,
            tally.Declared() is { } declared ? Declared(declared) : null,
            [.. tally.Values().Select(value => new ValueView(value.Value, value.Calls))],
            tally.OtherValues(),
            tally.WithheldValues(),
            [.. tally.Evidence()],
            tally.UnlistedEvidence());
    }

    private static DeclaredView Declared(DeclaredField field) =>
        new(field.Required, field.Type(), field.Format(), [.. field.Enumeration()]);
}
