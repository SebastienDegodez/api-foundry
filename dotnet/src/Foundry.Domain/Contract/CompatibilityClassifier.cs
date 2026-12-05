using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>
/// <c>diff.classifier v1</c> (E1.14, E1.12, PRD §8): compares the shape of a contract with the shape of the contract
/// proposed to replace it and classifies every difference, breaking, compatible or risky for clients. A fact of the
/// current shape the proposed one no longer holds is removed, a new fact added. An operation, a response, a parameter or
/// a property removed or added holds the facts under it: they are not listed again, and the verdict of the change is the
/// worst of its own and of its required flag (a property added as required to a request breaks its clients). The changes
/// that may hold one are looked up by place (<see cref="ChangeIndex"/>), so a large contract is classified in time
/// proportional to its changes. Pure and deterministic.
/// </summary>
public static class CompatibilityClassifier
{
    /// <summary>The algorithm and its version, as every classification cites it.</summary>
    public static readonly AlgorithmReference Algorithm = new("diff.classifier", 1);

    public static CompatibilityReport Classify(ContractShape current, ContractShape proposed)
    {
        var before = new ImplicitAlternatives(proposed.Facts).Aligned(current.Facts);
        var after = new ImplicitAlternatives(current.Facts).Aligned(proposed.Facts);
        var changes = Changes(before.MissingFrom(after), ChangeSign.Removed).Concat(Changes(after.MissingFrom(before), ChangeSign.Added)).ToList();
        var index = ChangeIndex.Of(changes);
        return new CompatibilityReport(
            new ClassifiedChanges(changes.Where(change => !index.Held(change)).Select(change => new ClassifiedChange(change, index.Verdict(change)))),
            current.Version);
    }

    private static IEnumerable<ContractChange> Changes(IEnumerable<ShapeFact> facts, ChangeSign sign) =>
        facts.Where(fact => fact.Facet.Kind.Compared).Select(fact => new ContractChange(fact, sign));
}
