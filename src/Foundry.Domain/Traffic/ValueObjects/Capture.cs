namespace Foundry.Domain.Traffic;

/// <summary>
/// How an exchange was captured (E2.9, E2.17, FR-303): by a Collector, with the trace of its span and the service that
/// called it when the spans name them, or by a person who imported a HAR file, which names neither.
/// </summary>
public sealed record Capture(SpanTrail Trail, ExchangeSource Source)
{
    /// <summary>The trace of its span, none for a HAR call (E2.9).</summary>
    public TraceId? Trace => Trail.Trace;

    /// <summary>The service that called it, none when no span nor header names one (FR-303).</summary>
    public ServiceName? Caller => Trail.Caller;

    /// <summary>A span a Collector exported, of that trail.</summary>
    public static Capture Span(SpanTrail trail) => new(trail, ExchangeSource.Collector);

    /// <summary>A call of a HAR file a person imported.</summary>
    public static Capture HarImport() => new(SpanTrail.None, ExchangeSource.HarImport);
}
