using System.Globalization;
using System.Net;
using System.Text;
using DotNet.Testcontainers.Builders;
using static Foundry.IntegrationTest.Traffic.OtlpExports;

namespace Foundry.IntegrationTest.Traffic;

/// <summary>
/// A standard OpenTelemetry Collector, configured only, exports to Foundry (E2.1, E2.7; PRD §19, Sources, zone 4): the
/// Collector of the OpenTelemetry project in a container receives the recorded pastry session in the JSON encoding of
/// OTLP, drops the authorization header as the configuration of zone 4 says, and exports it three times, as each team's
/// Collector may, in the three encodings of OTLP (E2.1, FR-201, AC-01): with its <c>otlphttp</c> exporter in protobuf and
/// in JSON, gzip, and with its <c>otlp</c> exporter in gRPC, gzip, to Foundry's receiver with the token of payments-team
/// read from its environment; its pastry Baba is renamed, to tell it from the exports the other tests send directly
/// (Java: <c>CollectorExportIT</c>). The container reaches the receiver of the host through Docker's host gateway, under
/// the name Testcontainers gives the host (<c>host.testcontainers.internal</c>), without the extra container Testcontainers'
/// exposed host ports start. Needs Docker.
/// </summary>
[Collection(OtlpReceiverTests.Name)]
public sealed class CollectorExportTest(OtlpHost host)
{
    private const string Collector = "otel/opentelemetry-collector:0.115.0";
    private const string Configuration = """
        receivers:
          otlp:
            protocols:
              http:
                endpoint: 0.0.0.0:4318
        processors:
          batch:
            send_batch_size: 2048
            send_batch_max_size: 2048
          attributes/mask:
            actions:
              - key: http.request.header.authorization
                action: delete
        exporters:
          otlphttp/foundry:
            endpoint: http://host.testcontainers.internal:HTTP_PORT
            headers:
              x-foundry-token: ${env:FOUNDRY_TOKEN}
          otlphttp/json:
            endpoint: http://host.testcontainers.internal:HTTP_PORT
            encoding: json
            headers:
              x-foundry-token: ${env:FOUNDRY_TOKEN}
          otlp/grpc:
            endpoint: host.testcontainers.internal:GRPC_PORT
            tls:
              insecure: true
            headers:
              x-foundry-token: ${env:FOUNDRY_TOKEN}
        service:
          pipelines:
            traces:
              receivers: [otlp]
              processors: [attributes/mask, batch]
              exporters: [otlphttp/foundry, otlphttp/json, otlp/grpc]
        """;

    private const string Baba = "/pastry/Baba";
    private const string Collected = "/pastry/Baba-through-the-collector";

    [Fact]
    public async Task A_standard_collector_exports_the_pastry_session_to_foundry_with_the_token_of_its_environment()
    {
        var before = ReceivedTraffic.Exchanges(host);
        var receiver = host.Receiver;
        await using var collector = new ContainerBuilder(Collector)
            .WithResourceMapping(Encoding.UTF8.GetBytes(Configuration.Replace("HTTP_PORT", receiver.Port.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal).Replace("GRPC_PORT", receiver.GrpcPort.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)), "/etc/otelcol/config.yaml")
            .WithEnvironment("FOUNDRY_TOKEN", PaymentsToken)
            .WithExtraHost("host.testcontainers.internal", "host-gateway")
            .WithPortBinding(4318, assignRandomHostPort: true)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilMessageIsLogged("Everything is ready"))
            .Build();
        await collector.StartAsync(TestContext.Current.CancellationToken);

        using var client = new HttpClient();
        using var sent = await client.PostAsync(
            new Uri($"http://{collector.Hostname}:{collector.GetMappedPublicPort(4318)}/v1/traces"),
            new StringContent(SessionJson().Replace(Baba, Collected, StringComparison.Ordinal), Encoding.UTF8, "application/json"),
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, sent.StatusCode);

        Assert.Equal(before + 36, await ExchangesWithinAsync(before + 36, TimeSpan.FromSeconds(30)));
        var collected = ReceivedTraffic.OfPath(host, Collected);
        Assert.Equal(3, collected.Count);
        Assert.Single(collected.Distinct());
        Assert.Equal("accept=application/json", collected[0].RequestHeaders);
    }

    private async Task<int> ExchangesWithinAsync(int expected, TimeSpan timeout)
    {
        var deadline = DateTimeOffset.UtcNow + timeout;
        var count = ReceivedTraffic.Exchanges(host);
        while (count < expected && DateTimeOffset.UtcNow < deadline)
        {
            await Task.Delay(250, TestContext.Current.CancellationToken);
            count = ReceivedTraffic.Exchanges(host);
        }

        return count;
    }
}
