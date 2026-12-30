using Foundry.Domain.Traffic;
using HttpMethod = Foundry.Domain.Traffic.HttpMethod;

namespace Foundry.UnitTest.FlowBindings;

/// <summary>What the resource and the span of a read name: its service, its host and the version of its service, each optional.</summary>
internal sealed record ReadBy(string? Service, string? Host, string? Version);

/// <summary>
/// The receptions of the scenarios of flow-conditions.feature: reads of a path as the OTLP readers give them to the
/// domain, with the <c>service.version</c> of the resource beside its <c>service.name</c>, or as a HAR import keeps them.
/// </summary>
internal static class FlowReads
{
    public static ReceivedTraffic Of(int reads, string path, ReadBy by)
    {
        var attributes = new Dictionary<string, string>
        {
            ["http.request.method"] = "GET",
            ["url.path"] = path,
            ["http.response.status_code"] = "200",
        };
        Add(attributes, "service.name", by.Service);
        Add(attributes, "server.address", by.Host);
        Add(attributes, "service.version", by.Version);
        var spans = Enumerable.Range(0, reads).Select(_ => new Span(SpanKind.Server, new SpanAttributes(attributes)));
        return new ReceivedTraffic(FlowTraffic.Now, new Spans([.. spans]).Receive(BodyAttributes.Standard()));
    }

    public static ReceivedTraffic Imported(string path)
    {
        var nothing = new HttpMessage(new Headers(new Dictionary<string, string>()), null);
        var call = Exchange.Imported(
            new ExchangeRequest(new RequestLine(new HttpMethod("GET"), new RequestTarget(path, null)), nothing),
            new ExchangeResponse(new StatusCode(200), nothing));
        return new ReceivedTraffic(FlowTraffic.Now, new Reception(new Exchanges([call]), new IgnoredSpans(0)));
    }

    private static void Add(Dictionary<string, string> attributes, string name, string? value)
    {
        if (value is not null)
        {
            attributes[name] = value;
        }
    }
}
