namespace Foundry.Domain.Traffic;

/// <summary>
/// A span as the OTLP reception reads it: its kind and its attributes. Only an HTTP server span, a <c>SERVER</c> span
/// that names its <c>http.request.method</c>, its <c>url.path</c> and its <c>http.response.status_code</c>, becomes an
/// exchange, of the flow its <c>service.name</c> and <c>server.address</c> name (E2.4); any other span is ignored (E2.7).
/// </summary>
public sealed record Span(SpanKind Kind, SpanAttributes Attributes)
{
    /// <summary>
    /// The exchange of an HTTP server span, its bodies read from the team's body attributes (E2.2); none for any other
    /// span.
    /// </summary>
    public Exchange? Exchange(BodyAttributes bodies)
    {
        var line = Kind == SpanKind.Server ? Attributes.RequestLine() : null;
        var status = line is null ? null : Attributes.Status();
        return line is null || status is null
            ? null
            : new Exchange(Attributes.Origin(), new HttpCall(
                new ExchangeRequest(line, Attributes.Request(bodies.Request)),
                new ExchangeResponse(status, Attributes.Response(bodies.Response))));
    }
}
