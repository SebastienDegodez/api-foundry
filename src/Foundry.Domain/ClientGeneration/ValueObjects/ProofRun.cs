namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// When a proof of the generator succeeded and on which reference contract (FR-404, EP-004-S03); older than the staleness
/// threshold of the portal, it is shown as such (Q2).
/// </summary>
public sealed record ProofRun(DateTimeOffset ProvedAt, ReferenceContract Contract)
{
    /// <summary>Whether this run, read at <paramref name="now"/>, is older than <paramref name="threshold"/>.</summary>
    public bool IsOlderThan(TimeSpan threshold, DateTimeOffset now) => now - ProvedAt > threshold;
}
