using System.Text;
using Foundry.Application.Traffic;
using Foundry.Domain.Traffic;
using Foundry.Infrastructure.Traffic;
using Foundry.UnitTest.FlowBindings;
using Google.Protobuf;
using OpenTelemetry.Proto.Collector.Trace.V1;

namespace Foundry.UnitTest.Traffic;

/// <summary>The <c>service.version</c> of a flow (E2.4): read from the resource of an export, untrusted text bounded (§11 Données).</summary>
public sealed class ServiceVersionTest
{
    private const string Named = """{"key":"service.name","value":{"stringValue":"orders-svc"}}""";
    private const string Versioned = """{"key":"service.version","value":{"stringValue":"2.0.0"}}""";

    [Fact]
    public void A_blank_or_too_long_version_reads_as_unknown_never_cut()
    {
        Assert.Equal(["2.0.0", null, null], new[] { " 2.0.0 ", " ", new string('1', 256) }.Select(text => ServiceVersion.Read(text)?.Value));
        Assert.Equal(new string('1', 255), ServiceVersion.Read(new string('1', 255))?.Value);
        Assert.Null(Flow.Unnamed().Version);
        Assert.Null(Flow.Observed("orders-svc", null).Version);
    }

    [Theory]
    [InlineData(Named + "," + Versioned, "", "orders-svc 2.0.0")]
    [InlineData(Named, "", "orders-svc -")]
    [InlineData(Versioned, "", "- 2.0.0")]
    [InlineData(Named + "," + Versioned, """,{"key":"service.version","value":{"stringValue":"3.0.0"}}""", "orders-svc 3.0.0")]
    [InlineData(Named + "," + Versioned, "," + Named, "orders-svc 2.0.0")]
    [InlineData(Named + "," + Versioned, """,{"key":"service.name","value":{"stringValue":"own-svc"}}""", "own-svc -")]
    [InlineData("", "", "- -")]
    public async Task Each_span_takes_the_version_of_its_resource_unless_it_names_another_service(string resource, string own, string expected)
    {
        var json = $$$"""
            {"resourceSpans":[{"resource":{"attributes":[{{{resource}}}]},"scopeSpans":[{"spans":[{"kind":2,"attributes":[
              {"key":"http.request.method","value":{"stringValue":"GET"}},
              {"key":"url.path","value":{"stringValue":"/orders/A-1"}},
              {"key":"http.response.status_code","value":{"intValue":"200"}}{{{own}}}]}]}]}]}
            """;
        var protobuf = JsonParser.Default.Parse<ExportTraceServiceRequest>(json).ToByteArray();

        Assert.Equal(expected, await FlowOf(TraceEncoding.Json, Encoding.UTF8.GetBytes(json)));
        Assert.Equal(expected, await FlowOf(TraceEncoding.Protobuf, protobuf));
    }

    [Fact]
    public void The_log_counts_the_characters_of_the_version()
    {
        var without = InMemoryExchangeLog.Characters(FlowReads.Of(1, "/orders", new ReadBy("orders-svc", null, null)));

        Assert.Equal(without + 5, InMemoryExchangeLog.Characters(FlowReads.Of(1, "/orders", new ReadBy("orders-svc", null, "2.0.0"))));
    }

    [Fact]
    public async Task The_exchanges_published_carry_the_version()
    {
        var traffic = new FlowTraffic();
        var team = new Domain.SharedKernel.TeamSpaceId("payments-team");
        traffic.Append(team, FlowReads.Of(1, "/orders", new ReadBy("orders-svc", null, "2.0.0")));
        traffic.Append(team, FlowReads.Imported("/orders"));

        var published = await new TrafficObservations(traffic, traffic, traffic).ListAsync(team, TestContext.Current.CancellationToken);

        Assert.Equal(["2.0.0", null], published.Select(exchange => exchange.Version));
    }

    private static async Task<string> FlowOf(TraceEncoding encoding, byte[] payload)
    {
        var spans = await new OtlpTraces().SpansAsync(encoding, payload, TestContext.Current.CancellationToken);
        var flow = new Spans(spans).Receive(BodyAttributes.Standard()).Exchanges.All.Single().Flow;
        return (flow.Service?.Value ?? "-") + " " + (flow.Version?.Value ?? "-");
    }
}
