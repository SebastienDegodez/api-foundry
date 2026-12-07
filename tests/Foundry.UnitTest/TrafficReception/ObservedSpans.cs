using Foundry.Domain.Traffic;

namespace Foundry.UnitTest.TrafficReception;

/// <summary>
/// Builds the spans the scenarios name, in business words, with the attributes of OpenTelemetry's HTTP and database
/// conventions, as the OTLP reader gives them.
/// </summary>
internal static class ObservedSpans
{
    /// <summary>An HTTP server span: <c>GET /pastry/Millefeuille</c>, its status, its headers and, under the attribute named, its response body.</summary>
    public static Span HttpServer(string request, int status, IReadOnlyDictionary<string, string> headers, string bodyAttribute, string? body)
    {
        var space = request.IndexOf(' ', StringComparison.Ordinal);
        var target = request[(space + 1)..];
        var question = target.IndexOf('?', StringComparison.Ordinal);
        var attributes = new Dictionary<string, string>(headers)
        {
            ["http.request.method"] = request[..space],
            ["url.path"] = question < 0 ? target : target[..question],
            ["http.response.status_code"] = status.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["http.route"] = "/pastry/{name}",
            ["server.address"] = "api-pastry",
            [SpanAttributes.Service] = Foundry.UnitTest.Traffic.ContractServices.Of(target),
        };
        if (question >= 0)
        {
            attributes["url.query"] = target[(question + 1)..];
        }

        if (body is not null)
        {
            attributes[bodyAttribute] = body;
        }

        return new Span(SpanKind.Server, new SpanAttributes(attributes));
    }

    /// <summary>A read of Millefeuille, its response body under OpenTelemetry's attribute.</summary>
    public static Span MillefeuilleRead() =>
        HttpServer("GET /pastry/Millefeuille", 200, new Dictionary<string, string> { ["http.response.header.content-type"] = "application/json" },
            "http.response.body.content", "{\"name\":\"Millefeuille\",\"price\":4.5}");

    /// <summary>A database query span of the service: a client span, not an HTTP call.</summary>
    public static Span DatabaseQuery() =>
        new(SpanKind.Client, new SpanAttributes(new Dictionary<string, string>
        {
            ["db.system.name"] = "postgresql",
            ["db.query.text"] = "select * from pastry where name = $1",
            ["db.namespace"] = "pastries",
        }));
}
