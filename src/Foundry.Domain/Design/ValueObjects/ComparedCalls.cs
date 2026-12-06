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
    public ContractDivergences Compare(RestContract contract, PathDecisions decisions)
    {
        var templates = new OperationTemplates(contract.OperationKeys());
        var byOperation = new Dictionary<OperationKey, OperationComparison>();
        var matched = calls
            .Select(call => (Call: call, Match: templates.Match(call.Call.Target(), decisions)))
            .Where(pair => pair.Match is not null);
        foreach (var (call, match) in matched)
        {
            Comparison(contract, match!.Operation, byOperation)?.Compare(call, match);
        }

        return new ContractDivergences(contract.OperationKeys()
            .Select(key => byOperation.GetValueOrDefault(key))
            .OfType<OperationComparison>()
            .Where(comparison => comparison.Tally().Diverges())
            .Select(comparison => comparison.Divergent())
            .ToValueList());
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
