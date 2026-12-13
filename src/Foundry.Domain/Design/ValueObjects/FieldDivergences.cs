using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The field divergences of the contracts a team space owns or shares (E2.9, E2.10, E2.11): each contract whose owner
/// admits the team, the first contract read per API, compared field by field with the calls that reach its API (those of
/// the flows bound to it and the recorded ones, never those of an unmatched flow). An API none of whose calls diverges,
/// or whose comparison fails (a call that cannot be read included), is left out, never failing the list (§11 Données).
/// Built from plain values: the caller reads the ports and passes what it read; this value reads nothing.
/// </summary>
public sealed class FieldDivergences
{
    private readonly ValueList<ApiFieldDivergences> apis;

    public FieldDivergences(
        TeamSpaceId teamSpaceId, IReadOnlyList<FieldContract> contracts, IReadOnlyList<FlowCall> calls, PathDecisions decisions)
    {
        var compared = new HashSet<ApiIdentity>();
        apis = contracts
            .Where(contract => contract.Owned.Owner.Admits(teamSpaceId))
            .Where(contract => compared.Add(contract.Owned.Contract.Api))
            .Select(contract => Divergences(contract, calls, decisions))
            .OfType<ApiFieldDivergences>()
            .ToValueList();
    }

    /// <summary>The APIs whose calls diverge from their contract, in the order their contracts were read.</summary>
    public ValueList<ApiFieldDivergences> Apis => apis;

    private static ApiFieldDivergences? Divergences(FieldContract contract, IReadOnlyList<FlowCall> calls, PathDecisions decisions)
    {
        try
        {
            return Compared(contract, calls.Where(call => call.Reach.Reaches(contract.Owned.Contract.Api)).ToList(), decisions);
        }
        catch (Exception failed) when (failed is not OutOfMemoryException)
        // Stryker disable once Block : Stryker ends the mutated method with return default, the null this block returns
        {
            return null;
        }
    }

    private static ApiFieldDivergences? Compared(FieldContract contract, IReadOnlyList<FlowCall> reaching, PathDecisions decisions)
    {
        if (reaching.Any(call => call.Compared is null))
        {
            return null;
        }

        var divergences = new ComparedCalls(reaching.Select(call => call.Compared).OfType<ComparedCall>())
            .Compare(contract.Owned.Contract, decisions);
        return divergences.Operations.Count == 0 ? null : new ApiFieldDivergences(contract, divergences);
    }
}
