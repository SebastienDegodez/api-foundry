namespace Foundry.Domain.Traffic;

/// <summary>
/// The kind of a span, as OpenTelemetry names it: only a <c>SERVER</c> span can describe an HTTP call the observed
/// service answered (E2.7).
/// </summary>
public enum SpanKind
{
    Unspecified,
    Internal,
    Server,
    Client,
    Producer,
    Consumer,
}
