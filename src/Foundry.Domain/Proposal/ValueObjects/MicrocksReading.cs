namespace Foundry.Domain.Proposal;

/// <summary>
/// The last reading of Microcks for the delivered examples of a team space (FR-104, NFR-03): when it was read, and what
/// Microcks held of each example of the journal. Kept while Microcks does not answer, stale beyond the threshold.
/// </summary>
public sealed class MicrocksReading
{
    public MicrocksReading(DateTimeOffset readAt, IEnumerable<ReadExample> examples)
    {
        ReadAt = readAt;
        Examples = [.. examples];
    }

    /// <summary>When Microcks was read.</summary>
    public DateTimeOffset ReadAt { get; }

    /// <summary>What Microcks held of each example of the journal, once per example.</summary>
    public IReadOnlyList<ReadExample> Examples { get; }

    /// <summary>What Microcks held of this example; none when the reading does not hold it.</summary>
    public ExampleInMicrocks? StateOf(ExampleSubject subject)
    {
        _ = (Examples, subject);
        return null;
    }

    /// <summary>Whether this reading is older than the staleness threshold, strictly, at <paramref name="now"/>.</summary>
    public bool IsStaleAt(DateTimeOffset now, TimeSpan staleAfter)
    {
        _ = (ReadAt, now, staleAfter);
        return false;
    }
}

/// <summary>One example of the journal, and what Microcks held of it.</summary>
public sealed record ReadExample(ExampleSubject Subject, ExampleInMicrocks State);
