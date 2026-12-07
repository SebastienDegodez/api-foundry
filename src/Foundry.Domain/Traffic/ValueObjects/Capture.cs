namespace Foundry.Domain.Traffic;

/// <summary>
/// How an exchange was captured (E2.9, E2.17): by a Collector, with the trace of its span when the span names one, or by
/// a person who imported a HAR file, which names no trace.
/// </summary>
public sealed record Capture(TraceId? Trace, ExchangeSource Source)
{
    /// <summary>A span a Collector exported, of that trace or of none.</summary>
    public static Capture Span(TraceId? trace) => new(trace, ExchangeSource.Collector);

    /// <summary>A call of a HAR file a person imported.</summary>
    public static Capture Recording() => new(null, ExchangeSource.Recording);
}
