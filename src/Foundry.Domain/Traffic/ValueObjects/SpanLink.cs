namespace Foundry.Domain.Traffic;

/// <summary>
/// A span as another span of the same trace points to it (FR-303): its trace id and its span id, as the OTLP reader gives
/// them in hexadecimal, any case.
/// </summary>
internal sealed record SpanLink
{
    private SpanLink(string trace, string span)
    {
        Trace = trace;
        Span = span;
    }

    public string Trace { get; }

    public string Span { get; }

    /// <summary>The link of that trace id and span id, none when either is missing.</summary>
    public static SpanLink? Of(string? trace, string? span) =>
        trace is null || span is null ? null : new SpanLink(trace.ToLowerInvariant(), span.ToLowerInvariant());
}
