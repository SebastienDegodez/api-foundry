using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The examples a replay writes again for the version a pull request proposes (FR-302): the verified examples of the version
/// in force, by operation and name, never one « relu et livré » not replayed, one whose last test failed nor one the team's
/// rule accepted; and how many verified examples it leaves out because the new version removes their operation (Q1). Names
/// only, never a value (NFR-02).
/// </summary>
public sealed record ReplaySelection(ValueList<ExampleOfOperation> Examples, int Withdrawn)
{
    /// <summary>
    /// The verified examples of the version in force, those of an operation in <paramref name="removed"/> left out and
    /// counted (Q1).
    /// </summary>
    public static ReplaySelection Of(ApiExamples inForce, IReadOnlySet<OperationKey> removed)
    {
        var verified = inForce.VerifiedExamples();
        var kept = verified.Where(example => !removed.Contains(example.Operation)).ToValueList();
        return new(kept, verified.Count - kept.Count);
    }

    /// <summary>Whether it writes no example: then no replay pull request is opened.</summary>
    public bool IsEmpty() => Examples.Count == 0;

    /// <summary>Whether it writes this example.</summary>
    public bool Holds(ExampleOfOperation example) => Examples.Contains(example);

    /// <summary>The same selection, restricted to the examples among <paramref name="held"/>: those that can be written.</summary>
    public ReplaySelection Within(IEnumerable<ExampleOfOperation> held)
    {
        var found = held.ToHashSet();
        return this with { Examples = Examples.Where(found.Contains).ToValueList() };
    }

    /// <summary>Whether every example it writes is among <paramref name="held"/>: then they are available on the mock.</summary>
    internal bool AllAmong(IEnumerable<ExampleOfOperation> held)
    {
        var found = held.ToHashSet();
        return Examples.All(found.Contains);
    }
}
