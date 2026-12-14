namespace Foundry.Domain.Traffic;

/// <summary>
/// One HTTP call the observed service answered, normalised from an HTTP server span (E2.7): where it comes from, the
/// flow it belongs to (E2.4) and the trace of its span (E2.9), its request and its response, with their headers and
/// bodies as the sender recorded them (E2.2).
/// </summary>
public sealed record Exchange(ExchangeOrigin Origin, HttpCall Call)
{
    /// <summary>A call of a HAR file a person imported: no named flow (E2.17).</summary>
    public static Exchange Imported(ExchangeRequest request, ExchangeResponse response) =>
        new(ExchangeOrigin.Imported(), new HttpCall(request, response));

    /// <summary>An exchange of that flow, of no known trace.</summary>
    public Exchange(Flow flow, HttpCall call)
        : this(ExchangeOrigin.Of(flow), call)
    {
    }

    /// <summary>The flow it belongs to (E2.4).</summary>
    public Flow Flow => Origin.Flow;

    /// <summary>The trace of the span it was read from, none for a HAR call (E2.9).</summary>
    public TraceId? Trace => Origin.Trace;

    /// <summary>The service that called it, none when no span nor header names one (FR-303).</summary>
    public ServiceName? Caller => Origin.Caller;

    /// <summary>Whether a person imported it from a HAR file (E2.17).</summary>
    public bool Recorded => Origin.Recorded;

    public ExchangeRequest Request => Call.Request;

    public ExchangeResponse Response => Call.Response;

    /// <summary>Whether the exchange carries its response body: without it, the candidate example it gives is marked incomplete (E2.3).</summary>
    public bool IsComplete => Response.Message.Body is not null;

    /// <summary>The names of the credential headers its request or response carries unmasked (§11 Données, E2.17).</summary>
    internal IEnumerable<string> ExposedCredentials() =>
        Request.Message.ExposedCredentials().Concat(Response.Message.ExposedCredentials());

    /// <summary>The names of the credential parameters its request's query carries unmasked (§11 Données, E2.17).</summary>
    internal IEnumerable<string> ExposedQueryCredentials(CredentialQuery credentials) =>
        Request.Line.Target.ExposedCredentials(credentials);

    /// <summary>The same exchange without its credential headers and query parameters (§11 Données, E2.17).</summary>
    internal Exchange WithoutCredentials(CredentialQuery credentials) =>
        new(Origin, new HttpCall(
            new ExchangeRequest(
                new RequestLine(Request.Line.Method, Request.Line.Target.WithoutCredentials(credentials)),
                Request.Message.WithoutCredentials()),
            new ExchangeResponse(Response.Status, Response.Message.WithoutCredentials())));
}
