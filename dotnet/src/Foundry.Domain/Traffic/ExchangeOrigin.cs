namespace Foundry.Domain.Traffic;

/// <summary>
/// Where an exchange comes from (E2.4, E2.9): the flow it belongs to and the trace of the span it was read from, none
/// for a HAR call.
/// </summary>
public sealed record ExchangeOrigin(Flow Flow, TraceId? Trace)
{
    /// <summary>An exchange of that flow, of no known trace.</summary>
    public static ExchangeOrigin Of(Flow flow) => new(flow, null);
}
