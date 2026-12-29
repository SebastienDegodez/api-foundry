namespace Foundry.Application.Traffic.Published;

/// <summary>
/// Published language: one exchange of a team space, as plain values: its method, path, query, status, headers and
/// bodies as the sender recorded them (E2.2, E2.7), and the flow it belongs to: the service its Collector named
/// (<c>service.name</c>) and the host it reached, either unknown (E2.4), and the trace id of its span, unknown for a HAR
/// call (E2.9), and whether a person imported it from a HAR file (E2.17); the service that called it, when its client
/// span or its request header <c>Foundry-Caller</c> names one (FR-303).
/// </summary>
public sealed class ObservedExchange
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
        string? traceId,
        bool recorded = false)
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
        Recorded = recorded;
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

    /// <summary>Whether a person imported it from a HAR file: it then reaches every contract its path matches.</summary>
    public bool Recorded { get; }

    /// <summary>The service that called it, none when no client span nor <c>Foundry-Caller</c> header names one (FR-303).</summary>
    public string? Caller { get; init; }

    /// <summary>The version of the service, its <c>service.version</c>; unknown for a HAR call, which names none (E2.4).</summary>
    public string? Version { get; init; }
}
