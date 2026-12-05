using Foundry.Domain.Traffic;
using HttpMethod = Foundry.Domain.Traffic.HttpMethod;

namespace Foundry.UnitTest.HarImport;

/// <summary>
/// The calls of a HAR file, as the HAR reader gives them, in business words: a browser session on API Pastry and its CDN,
/// some of its requests or responses carrying a header the scenario names (Java: RecordedSession).
/// </summary>
internal sealed record RecordedSession(IReadOnlyList<RecordedCall> Calls)
{
    private const string Accept = "accept";

    public static RecordedSession Of(string host, int status, string body, int count) =>
        new([.. Enumerable.Range(0, count).Select(_ => Call(host, "/pastry/Millefeuille", status, body))]);

    public RecordedSession WithAssets(string host, int count) =>
        new([.. Calls, .. Enumerable.Range(0, count).Select(_ => Call(host, "/assets/app.js", 200, null))]);

    public int Size => Calls.Count;

    public Recording Recording() => new(new(Calls), new IgnoredEntries(0));

    /// <summary>The first calls, their request carrying that header besides its own.</summary>
    public RecordedSession WithRequestHeader(int count, string name, string value) =>
        Changed(count, call => new Exchange(
            new ExchangeRequest(call.Exchange.Request.Line, With(call.Exchange.Request.Message, name, value)), call.Exchange.Response));

    /// <summary>The first calls, their response carrying that header besides its own.</summary>
    public RecordedSession WithResponseHeader(int count, string name, string value) =>
        Changed(count, call => new Exchange(
            call.Exchange.Request, new ExchangeResponse(call.Exchange.Response.Status, With(call.Exchange.Response.Message, name, value))));

    /// <summary>The first calls, their request aimed at that target instead of its own.</summary>
    public RecordedSession WithTarget(int count, string target)
    {
        var pathAndQuery = target.Split('?', 2);
        var requestTarget = new RequestTarget(pathAndQuery[0], pathAndQuery.Length == 2 ? pathAndQuery[1] : null);
        return Changed(count, call => new Exchange(
            new ExchangeRequest(new RequestLine(call.Exchange.Request.Line.Method, requestTarget), call.Exchange.Request.Message),
            call.Exchange.Response));
    }

    private RecordedSession Changed(int count, Func<RecordedCall, Exchange> change) =>
        new([.. Calls.Select((call, index) => index < count ? new RecordedCall(call.Host, change(call)) : call)]);

    private static HttpMessage With(HttpMessage message, string name, string value)
    {
        var headers = new SortedDictionary<string, string>(message.Headers.Values.ToDictionary(), StringComparer.Ordinal)
        {
            [name.ToLowerInvariant()] = value,
        };
        return new HttpMessage(new Headers(headers), message.Body);
    }

    private static RecordedCall Call(string host, string path, int status, string? body) =>
        new(new HostName(host), new Exchange(
            new ExchangeRequest(new RequestLine(new HttpMethod("GET"), new RequestTarget(path, null)),
                new HttpMessage(new Headers(new Dictionary<string, string> { [Accept] = "application/json" }), null)),
            new ExchangeResponse(new StatusCode(status),
                new HttpMessage(new Headers(new Dictionary<string, string> { ["content-type"] = "application/json" }),
                    body is null ? null : new MessageBody(body)))));
}
