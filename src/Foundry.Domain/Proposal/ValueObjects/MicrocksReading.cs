using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// The last reading of Microcks for the delivered examples of a team space (FR-104, NFR-03): when it was read, and what
/// Microcks held of each example of the journal. Kept while Microcks does not answer, stale beyond the threshold.
/// </summary>
public sealed class MicrocksReading
{
    public MicrocksReading(DateTimeOffset readAt, IEnumerable<ExampleReading> examples)
    {
        ReadAt = readAt;
        Examples = [.. examples];
    }

    /// <summary>When Microcks was read.</summary>
    public DateTimeOffset ReadAt { get; }

    /// <summary>What Microcks held of each example of the journal, once per example.</summary>
    public IReadOnlyList<ExampleReading> Examples { get; }

    /// <summary>
    /// The reading, at <paramref name="readAt"/>, of these examples of the journal, each once, in what Microcks holds of its
    /// API name.
    /// </summary>
    public static MicrocksReading Read(DateTimeOffset readAt, IEnumerable<ExampleSubject> examples, Func<ApiName, ApiInMicrocks> microcks) =>
        new(readAt, examples.Distinct().Select(subject => new ExampleReading(subject, microcks(subject.Api.Name).StateOf(subject))));

    /// <summary>What Microcks held of this example; none when the reading does not hold it.</summary>
    public ExampleInMicrocks? StateOf(ExampleSubject subject) => Examples.FirstOrDefault(read => read.Subject == subject)?.State;

    /// <summary>Whether this reading is older than the staleness threshold, strictly, at <paramref name="now"/> (NFR-03).</summary>
    public bool IsStaleAt(DateTimeOffset now, TimeSpan staleAfter) => now - ReadAt > staleAfter;
}

/// <summary>One example of the journal, and what Microcks held of it.</summary>
public sealed record ExampleReading(ExampleSubject Subject, ExampleInMicrocks State);
