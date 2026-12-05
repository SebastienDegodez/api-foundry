using Foundry.Domain.Traffic;
using HttpMethod = Foundry.Domain.Traffic.HttpMethod;

namespace Foundry.UnitTest.Traffic;

/// <summary>The flow of an exchange (E2.4): the service.name and server.address of its span, untrusted text bounded (§11 Données). Java: FlowTest.</summary>
public sealed class FlowTest
{
    [Fact]
    public void A_server_span_gives_the_service_and_the_host_of_its_flow()
    {
        var exchange = new Span(SpanKind.Server, new SpanAttributes(new Dictionary<string, string>
        {
            ["http.request.method"] = "GET",
            ["url.path"] = "/orders/A-1",
            ["http.response.status_code"] = "200",
            ["service.name"] = " orders-svc ",
            ["server.address"] = "Orders.Local",
        })).Exchange(BodyAttributes.Standard());

        Assert.NotNull(exchange);
        Assert.Equal(new Flow(new ServiceName("orders-svc"), new HostName("orders.local")), exchange.Flow);
        Assert.Equal("/orders/A-1", exchange.Request.Line.Target.Path);
        Assert.Equal(200, exchange.Response.Status.Value);
    }

    [Fact]
    public void A_blank_or_too_long_service_or_host_reads_as_unknown_never_cut()
    {
        Assert.Equal(
            [Flow.Unnamed(), Flow.Unnamed(), new Flow(new ServiceName(new string('s', 255)), new HostName(new string('h', 253)))],
            new[]
            {
                Flow.Observed(" ", " "),
                Flow.Observed(new string('s', 256), new string('h', 254)),
                Flow.Observed(new string('s', 255), new string('h', 253)),
            });
        Assert.Throws<ArgumentException>(() => new ServiceName(" "));
        Assert.Throws<ArgumentException>(() => new ServiceName(new string('s', 256)));
        Assert.Equal(new ServiceName("s"), ServiceName.Read(" s "));
    }

    [Fact]
    public void An_exchange_without_flow_is_unnamed_and_keeps_its_flow_without_credentials()
    {
        var unnamed = new Exchange(
            new ExchangeRequest(new RequestLine(new HttpMethod("GET"), new RequestTarget("/a", null)), new HttpMessage(new Headers([]), null)),
            new ExchangeResponse(new StatusCode(200), new HttpMessage(new Headers([]), null)));
        Assert.Equal(Flow.Unnamed(), unnamed.Flow);

        var named = Flow.Observed("orders-svc", null);
        Assert.Equal(named, new Exchange(named, unnamed.Call).WithoutCredentials(CredentialQuery.Standard()).Flow);
    }
}
