using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The examples a replay writes again for the version a pull request proposes (FR-302): the verified examples of the version
/// in force, by operation and name, never one « relu et livré » not replayed, one whose last test failed nor one the team's
/// rule accepted; and how many verified examples it leaves out because the new version removes their operation (Q1). Names
/// only, never a value (NFR-02). Beside them, the traffic samples of each operation the version touches (EP-003-S04).
/// </summary>
public sealed record ReplaySelection(VerifiedSelection Verified, SampledTraffic Traffic)
{
    /// <summary>These verified examples and this number left out, no traffic sample.</summary>
    public ReplaySelection(ValueList<ExampleOfOperation> examples, int withdrawn)
        : this(new VerifiedSelection(examples, withdrawn), SampledTraffic.None)
    {
    }

    /// <summary>The verified examples it writes, by operation and name.</summary>
    public ValueList<ExampleOfOperation> Examples => Verified.Examples;

    /// <summary>
    /// How many verified examples it leaves out because the new version removes their operation (Q1).
    /// </summary>
    public int Withdrawn => Verified.Withdrawn;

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

    /// <summary>
    /// The same selection, its samples dated as those of <paramref name="kept"/> when they are the same samples, by
    /// name and calls: a selection taken again at a later pass writes the same examples (Q2 of the replay).
    /// </summary>
    public ReplaySelection DatedAsFor(ReplaySelection kept) =>
        Traffic.Operations.Equals(kept.Traffic.Operations) ? this with { Traffic = Traffic with { SampledAt = kept.Traffic.SampledAt } } : this;

    /// <summary>Whether it writes no example: then no replay pull request is opened.</summary>
    public bool IsEmpty() => Examples.Count == 0;

    /// <summary>Whether it writes this example.</summary>
    public bool Holds(ExampleOfOperation example) => Examples.Contains(example);

    /// <summary>The same selection, restricted to the examples among <paramref name="held"/>: those that can be written.</summary>
    public ReplaySelection Within(IEnumerable<ExampleOfOperation> held)
    {
        var found = held.ToHashSet();
        return this with { Verified = Verified with { Examples = Examples.Where(found.Contains).ToValueList() } };
    }

    /// <summary>Whether every example it writes is among <paramref name="held"/>: then they are available on the mock.</summary>
    internal bool AllAmong(IEnumerable<ExampleOfOperation> held)
    {
        var found = held.ToHashSet();
        return Examples.Concat(Traffic.Examples()).All(found.Contains);
    }
}

/// <summary>The verified examples a replay writes, by operation and name, and how many it leaves out (Q1).</summary>
public sealed record VerifiedSelection(ValueList<ExampleOfOperation> Examples, int Withdrawn);
