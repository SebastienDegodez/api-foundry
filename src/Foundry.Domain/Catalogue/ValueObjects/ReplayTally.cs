namespace Foundry.Domain.Catalogue;

/// <summary>Requests of one kind a replay test replayed for an operation, and how many of them failed (FR-302, Q3).</summary>
public sealed record ReplayTally(int Replayed, int Failing)
{
    /// <summary>None replayed.</summary>
    public static ReplayTally None { get; } = new(0, 0);

    /// <summary>The same tally, one more request replayed, failing unless it <paramref name="passed"/>.</summary>
    public ReplayTally Counting(bool passed) => new(Replayed + 1, passed ? Failing : Failing + 1);
}

/// <summary>The traffic samples a replay test replayed for an operation, those refused, and the calls the refused ones represent.</summary>
public sealed record SampleTally(ReplayTally Samples, long RefusedCalls)
{
    /// <summary>None replayed.</summary>
    public static SampleTally None { get; } = new(ReplayTally.None, 0);

    /// <summary>The same tally, the sample of that name replayed, refused unless it <paramref name="passed"/>.</summary>
    public SampleTally Counting(string sample, bool passed) =>
        new(Samples.Counting(passed), passed ? RefusedCalls : checked(RefusedCalls + ReplayNames.CallsOf(sample)));
}

/// <summary>What a replay test found for an operation (FR-302): its verified examples and its traffic samples. Counts only (NFR-02).</summary>
public sealed record OperationReplay(ReplayTally Examples, SampleTally Samples)
{
    /// <summary>Nothing replayed.</summary>
    public static OperationReplay None { get; } = new(ReplayTally.None, SampleTally.None);

    /// <summary>
    /// The same counts, the request of that name counted by its prefix (Q5): <c>ex-</c> an example, <c>trafic-</c> a
    /// sample; another name counts for nothing.
    /// </summary>
    public OperationReplay Counting(string name, bool passed)
    {
        if (ReplayNames.IsExample(name))
        {
            return this with { Examples = Examples.Counting(passed) };
        }

        return ReplayNames.IsSample(name) ? this with { Samples = Samples.Counting(name, passed) } : this;
    }

    /// <summary>Whether it replayed an example or a sample: never « compatible » otherwise (Q2).</summary>
    public bool ReplayedAny() => Examples.Replayed + Samples.Samples.Replayed > 0;
}
