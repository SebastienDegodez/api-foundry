using Foundry.Application.Shared.Traffic;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using static Foundry.Application.Design.FieldDivergenceListViewModel;

namespace Foundry.Application.Design;

/// <summary>
/// Each contract the team space owns or shares (E2.9, E2.10, E2.11; §11 Isolation, API ownership rule), an API in both
/// sources being one, its repository's first, compared field by field with the calls <see cref="TrafficCalls"/> gives it:
/// those of the flows bound to it and the HAR calls its paths match, never those of an unmatched flow nor those exported
/// without a service (E2.4, E2.12). Another team's
/// API is never listed; a contract whose comparison fails is left out. Computed when read, from the traffic kept: no
/// score, no verdict (principle 7).
/// </summary>
public sealed class ListFieldDivergencesUseCase(
    TrafficFlows flows, ListObservedExchangesUseCase observedExchanges, IPathDecisionJournalGateway pathDecisions)
{
    private static readonly ValueList<RuleView> Catalogue = DivergenceRule.Values
        .Select(rule => new RuleView(rule.Identifier(), rule.Impact.Identifier(), rule.Level.Identifier()))
        .ToValueList();

    private readonly TrafficCalls calls = new(flows, observedExchanges, pathDecisions);

    public FieldDivergenceListViewModel Handle(ListFieldDivergencesQuery query)
    {
        var teamSpaceId = query.TeamSpaceId;
        var observed = calls.Of(teamSpaceId);
        var compared = new HashSet<ApiIdentity>();
        var apis = observed.Read.Contracts
            .Where(contract => contract.Owner.Admits(teamSpaceId))
            .Where(contract => compared.Add(contract.Contract.Api))
            .Select(contract => Divergences(contract, observed))
            .OfType<ApiDivergences>()
            .ToValueList();
        return new FieldDivergenceListViewModel(DivergenceRule.Algorithm.Text(), Catalogue, apis, observed.Read.Unreached);
    }

    private static ApiDivergences? Divergences(TeamRestContracts.ReadContract contract, TrafficCalls.Observed observed)
    {
        var api = contract.Contract.Api;
        try
        {
            var divergences = new ComparedCalls(observed.ForApi(api).Select(Compared)).Compare(contract.Contract, observed.Decisions);
            return divergences.Operations.Count == 0
                ? null
                : new ApiDivergences(
                    api.Name.Value, api.Version.Value, contract.Source, contract.Document.Name, [.. divergences.Operations.Select(Operation)]);
        }
        catch (Exception failed) when (failed is not OutOfMemoryException)
        // Stryker disable once Block : Stryker ends the mutated method with return default, the null this block returns
        {
            return null;
        }
    }

    private static ComparedCall Compared(ObservedExchange exchange) =>
        new(TrafficCalls.Call(exchange), new CallTrail(
            exchange.TraceId,
            exchange.ResponseHeaders.Keys.Select(name => name.ToLowerInvariant()).Distinct().Order(StringComparer.Ordinal).ToValueList()));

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
