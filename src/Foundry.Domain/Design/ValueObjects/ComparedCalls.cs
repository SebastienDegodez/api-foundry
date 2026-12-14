using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The calls a contract may take, in arrival order, compared with it field by field by the traffic table of
/// <c>diff.classifier v1</c> (E2.9, E2.11): each call matched to an operation as <c>traffic.dedup v1</c> matches it and
/// read once against it. A call that matches no operation is no divergence; an operation no call reached is never listed
/// (E2.10). Pure and deterministic.
/// </summary>
public sealed class ComparedCalls
{
    private readonly IReadOnlyList<ComparedCall> calls;

    public ComparedCalls(IEnumerable<ComparedCall> calls)
    {
        this.calls = [.. calls];
    }

    /// <summary>The divergences of the contract, a path a person kept fixed matching only an operation of that exact path (E2.12).</summary>
    public ContractDivergences Compare(RestContract contract, PathDecisions decisions) =>
        new(Compared(contract, decisions)
            .Where(comparison => comparison.Tally().Diverges())
            .Select(comparison => comparison.Divergent())
            .ToValueList());

    /// <summary>
    /// The counts of the calls (FR-102, FR-103, FR-303, NFR-02): of each operation some call reached, its calls, the calls
    /// each body field it declares appears in, the calls of each divergence and the calls each named service made; names
    /// and numbers only, never a value. A call that names no caller counts for no service.
    /// </summary>
    public ApiTrafficCounts Count(RestContract contract, PathDecisions decisions)
    {
        var matched = Matched(contract, decisions);
        return Compared(contract, matched)
            .Aggregate(ApiTrafficCounts.None(), (counts, comparison) => counts.Plus(comparison.Counts()))
            .Plus(ApiTrafficCounts.Of(matched
                .Where(pair => pair.Call.Trail.Caller is not null)
                .Select(pair => KeyValuePair.Create<ICountedTraffic, CallCount>(
                    new CountedCaller(pair.Match.Operation, pair.Call.Trail.Caller!), CallCount.One()))));
    }

    /// <summary>The comparison of each operation some call reached, in contract order.</summary>
    private List<OperationComparison> Compared(RestContract contract, PathDecisions decisions) => Compared(contract, Matched(contract, decisions));

    private static List<OperationComparison> Compared(RestContract contract, List<(ComparedCall Call, OperationMatch Match)> matched)
    {
        var byOperation = new Dictionary<OperationKey, OperationComparison>();
        foreach (var (call, match) in matched)
        {
            Comparison(contract, match.Operation, byOperation)?.Compare(call, match);
        }

        return [.. contract.OperationKeys().Select(key => byOperation.GetValueOrDefault(key)).OfType<OperationComparison>()];
    }

    /// <summary>Each call some operation of the contract matches, in arrival order, with its match.</summary>
    private List<(ComparedCall Call, OperationMatch Match)> Matched(RestContract contract, PathDecisions decisions)
    {
        var templates = new OperationTemplates(contract.OperationKeys());
        return
        [
            .. calls
                .Select(call => (Call: call, Match: templates.Match(call.Call.Target(), decisions)))
                .Where(pair => pair.Match is not null)
                .Select(pair => (pair.Call, pair.Match!)),
        ];
    }

    private static OperationComparison? Comparison(
        RestContract contract, OperationKey key, Dictionary<OperationKey, OperationComparison> byOperation)
    {
        if (byOperation.TryGetValue(key, out var known))
        {
            return known;
        }

        if (contract.Operation(key) is not { } operation)
        {
            return null;
        }

        return byOperation[key] = new OperationComparison(operation);
    }
}
