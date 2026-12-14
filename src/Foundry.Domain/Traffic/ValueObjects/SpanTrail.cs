namespace Foundry.Domain.Traffic;

/// <summary>
/// What the spans of an export tell of an exchange beyond the call itself (E2.9, FR-303): the trace of its span and the
/// service that called it, either unknown.
/// </summary>
public sealed record SpanTrail(TraceId? Trace, ServiceName? Caller)
{
    /// <summary>Neither a trace nor a caller: a HAR call, or a span that names neither.</summary>
    public static SpanTrail None { get; } = new(null, null);
}
