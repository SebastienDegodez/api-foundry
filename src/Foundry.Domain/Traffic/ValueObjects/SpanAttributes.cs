using System.Globalization;

namespace Foundry.Domain.Traffic;

/// <summary>
/// The attributes of a span by name, each written as text, read after the HTTP semantic conventions of OpenTelemetry
/// (<c>http.request.method</c>, <c>url.path</c>, <c>url.query</c>, <c>http.response.status_code</c>,
/// <c>http.request.header.&lt;name&gt;</c>, <c>http.response.header.&lt;name&gt;</c>, <c>server.address</c>), its
/// service (<c>service.name</c>, <c>service.version</c>) and the team's body attributes (E2.2, E2.4, E2.7).
/// </summary>
public sealed class SpanAttributes : IEquatable<SpanAttributes>
{
    /// <summary>The service of the span, its resource's as the OTLP reader gives it.</summary>
    public const string Service = "service.name";

    /// <summary>The version of its service, its resource's as the OTLP reader gives it (E2.4).</summary>
    public const string Version = "service.version";

    /// <summary>The trace id of the span, as the OTLP reader gives it (E2.9).</summary>
    public const string Trace = "trace_id";

    /// <summary>The span id of the span, as the OTLP reader gives it, in hexadecimal (FR-303).</summary>
    public const string SpanId = "span_id";

    /// <summary>The span id of the parent of the span, as the OTLP reader gives it, in hexadecimal (FR-303).</summary>
    public const string ParentSpanId = "parent_span_id";

    internal const string Method = "http.request.method";
    private const string Path = "url.path";
    private const string Query = "url.query";
    private const string StatusAttribute = "http.response.status_code";
    private const string RequestHeader = "http.request.header.";
    private const string ResponseHeader = "http.response.header.";
    private const string Host = "server.address";
    private const string CallerHeader = "foundry-caller";

    private readonly Dictionary<string, string> attributes;

    public SpanAttributes(IEnumerable<KeyValuePair<string, string>> attributes)
    {
        this.attributes = attributes.ToDictionary(StringComparer.Ordinal);
    }

    /// <summary>Its method and target: none without <c>url.path</c>.</summary>
    internal RequestLine? RequestLine() =>
        Value(Method) is { } method && Value(Path) is { } path
            ? new RequestLine(new HttpMethod(method), new RequestTarget(path, Value(Query)))
            : null;

    /// <summary>Its status code: none without a status between 100 and 599.</summary>
    internal StatusCode? Status() =>
        Value(StatusAttribute) is { } status && IsStatusCode(status) ? new StatusCode(int.Parse(status, CultureInfo.InvariantCulture)) : null;

    /// <summary>
    /// Where its exchange comes from: the flow its <c>service.name</c>, <c>service.version</c> and <c>server.address</c> name, its trace and the
    /// service that called it (E2.4, E2.9, FR-303).
    /// </summary>
    internal ExchangeOrigin Origin(ServiceName? caller) =>
        ExchangeOrigin.Spanned(
            Flow.Observed(ServiceRelease.Observed(Value(Service), Value(Version)), Value(Host)), new SpanTrail(Value(Trace) is { } trace ? TraceId.Read(trace) : null, caller));

    /// <summary>Its <c>service.name</c>, none when blank or too long.</summary>
    internal ServiceName? ServiceName() => Value(Service) is { } service ? Traffic.ServiceName.Read(service) : null;

    /// <summary>The span itself, as a child span of its trace points to it (FR-303).</summary>
    internal SpanLink? Link() => SpanLink.Of(Value(Trace), Value(SpanId));

    /// <summary>The parent span of its trace, the client span that sent its call when there is one (FR-303).</summary>
    internal SpanLink? ParentLink() => SpanLink.Of(Value(Trace), Value(ParentSpanId));

    /// <summary>The service its request header <c>Foundry-Caller</c> declares, any case of the name, none when blank or too long (FR-303).</summary>
    internal ServiceName? DeclaredCaller() =>
        Headers(RequestHeader).Value(CallerHeader) is { } caller ? Traffic.ServiceName.Read(caller) : null;

    internal HttpMessage Request(AttributeNames body) => Message(RequestHeader, body);

    internal HttpMessage Response(AttributeNames body) => Message(ResponseHeader, body);

    public bool Equals(SpanAttributes? other) =>
        other is not null
        && attributes.Count == other.attributes.Count
        && attributes.All(attribute => other.attributes.TryGetValue(attribute.Key, out var value) && value == attribute.Value);

    public override bool Equals(object? obj) => Equals(obj as SpanAttributes);

    // Stryker disable once Arithmetic : the hash negated, still equal for equal attributes; Equals is unchanged
    public override int GetHashCode() =>
        attributes.Aggregate(0, (hash, attribute) => hash + HashCode.Combine(attribute.Key, attribute.Value));

    /// <summary>A three-digit code, 1 to 5 first (<c>[1-5]\d\d</c>).</summary>
    private static bool IsStatusCode(string status) =>
        status.Length == 3 && status[0] is >= '1' and <= '5' && char.IsAsciiDigit(status[1]) && char.IsAsciiDigit(status[2]);

    private HttpMessage Message(string headerPrefix, AttributeNames body)
    {
        var content = body.Names.Select(Value).FirstOrDefault(value => value is not null);
        return new HttpMessage(Headers(headerPrefix), content is null ? null : new MessageBody(content));
    }

    /// <summary>
    /// The headers of one side by lower-case name; two attributes that differ only by case keep the value of the first in
    /// name order (<c>Accept</c> before <c>accept</c>).
    /// </summary>
    private Headers Headers(string prefix) =>
        new(attributes.Where(attribute => attribute.Key.StartsWith(prefix, StringComparison.Ordinal))
            .OrderBy(attribute => attribute.Key, StringComparer.Ordinal)
            .GroupBy(attribute => attribute.Key[prefix.Length..].ToLowerInvariant(), attribute => attribute.Value, StringComparer.Ordinal)
            .Select(header => KeyValuePair.Create(header.Key, header.First())));

    private string? Value(string name) =>
        attributes.GetValueOrDefault(name) is { } value && value.Trim() is { Length: > 0 } stripped ? stripped : null;
}
