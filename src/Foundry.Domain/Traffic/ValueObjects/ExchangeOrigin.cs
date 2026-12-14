namespace Foundry.Domain.Traffic;

/// <summary>
/// Where an exchange comes from (E2.4, E2.9, E2.17, FR-303): the flow it belongs to and how it was captured.
/// </summary>
public sealed record ExchangeOrigin(Flow Flow, Capture Capture)
{
    /// <summary>The trace of the span it was read from, none for a HAR call (E2.9).</summary>
    public TraceId? Trace => Capture.Trace;

    /// <summary>The service that called it, none when no span nor header names one (FR-303).</summary>
    public ServiceName? Caller => Capture.Caller;

    /// <summary>Whether a person imported it from a HAR file (E2.17).</summary>
    public bool Recorded => Capture.Source == ExchangeSource.HarImport;

    /// <summary>An exchange a Collector exported in that flow, of no known trace.</summary>
    public static ExchangeOrigin Of(Flow flow) => Spanned(flow, SpanTrail.None);

    /// <summary>An exchange a Collector exported in that flow, of that trail.</summary>
    public static ExchangeOrigin Spanned(Flow flow, SpanTrail trail) => new(flow, Capture.Span(trail));

    /// <summary>A call of a HAR file a person imported: no flow, no trace.</summary>
    public static ExchangeOrigin Imported() => new(Flow.Unnamed(), Capture.HarImport());
}
