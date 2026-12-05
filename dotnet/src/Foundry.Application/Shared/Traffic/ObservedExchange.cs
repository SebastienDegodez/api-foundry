namespace Foundry.Application.Shared.Traffic;

/// <summary>
/// Published language: one exchange of a team space, as plain values: its method, path, query, status, headers and
/// bodies as the sender recorded them (E2.2, E2.7), and the flow it belongs to: the service its Collector named
/// (<c>service.name</c>) and the host it reached, either unknown (E2.4), and the trace id of its span, unknown for a HAR
/// call (E2.9). Equal by value, its headers included, as the Java record.
/// </summary>
public sealed record ObservedExchange
{
    public ObservedExchange(
        string method,
        string path,
        string? query,
        int status,
        IReadOnlyDictionary<string, string> requestHeaders,
        string? requestBody,
        IReadOnlyDictionary<string, string> responseHeaders,
        string? responseBody,
        string? service,
        string? host,
        string? traceId)
    {
        Method = method;
        Path = path;
        Query = query;
        Status = status;
        RequestHeaders = new Dictionary<string, string>(requestHeaders, StringComparer.Ordinal);
        RequestBody = requestBody;
        ResponseHeaders = new Dictionary<string, string>(responseHeaders, StringComparer.Ordinal);
        ResponseBody = responseBody;
        Service = service;
        Host = host;
        TraceId = traceId;
    }

    public string Method { get; }

    public string Path { get; }

    public string? Query { get; }

    public int Status { get; }

    public IReadOnlyDictionary<string, string> RequestHeaders { get; }

    public string? RequestBody { get; }

    public IReadOnlyDictionary<string, string> ResponseHeaders { get; }

    public string? ResponseBody { get; }

    public string? Service { get; }

    public string? Host { get; }

    public string? TraceId { get; }

    public bool Equals(ObservedExchange? other) =>
        other is not null
        && (Method, Path, Query, Status, RequestBody, ResponseBody, Service, Host, TraceId)
            == (other.Method, other.Path, other.Query, other.Status, other.RequestBody, other.ResponseBody, other.Service, other.Host, other.TraceId)
        && SameHeaders(RequestHeaders, other.RequestHeaders)
        && SameHeaders(ResponseHeaders, other.ResponseHeaders);

    public override int GetHashCode() => HashCode.Combine(Method, Path, Query, Status, RequestBody, ResponseBody, Service, HashCode.Combine(Host, TraceId, RequestHeaders.Count, ResponseHeaders.Count));

    private static bool SameHeaders(IReadOnlyDictionary<string, string> one, IReadOnlyDictionary<string, string> other) =>
        one.Count == other.Count && one.All(header => other.TryGetValue(header.Key, out var value) && value == header.Value);
}
