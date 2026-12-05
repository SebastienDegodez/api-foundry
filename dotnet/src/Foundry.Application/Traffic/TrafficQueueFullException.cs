namespace Foundry.Application.Traffic;

/// <summary>
/// Refusal: the queue between reception and keeping does not admit the export (E2.1, §11 Scalabilité). Nothing of it is
/// kept; the sender retries after <see cref="RetryAfter"/>, and the same export is received whole once the queue is
/// emptied.
/// </summary>
public sealed class TrafficQueueFullException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "TrafficQueueFull";

    /// <summary>How long the sender waits before it retries.</summary>
    public static TimeSpan RetryAfter { get; } = TimeSpan.FromSeconds(1);
}
