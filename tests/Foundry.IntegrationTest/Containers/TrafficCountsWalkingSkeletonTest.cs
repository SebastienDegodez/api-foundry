using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Foundry.Api.Traffic;
using Foundry.IntegrationTest.Api;
using Google.Protobuf;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Proto.Collector.Trace.V1;
using OpenTelemetry.Proto.Common.V1;
using OpenTelemetry.Proto.Resource.V1;
using OpenTelemetry.Proto.Trace.V1;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The traffic counts (EP-001-S09, FR-102, FR-103) through the production wiring, against the shared Microcks of the run:
/// acme-payments 2.3.0 imported with the label that binds the flow refunds-svc to it; a first host receives the calls of
/// refunds.create on its OTLP receiver with the token of payments-team, then stops cleanly; a second host, on the same
/// shared volume, sums the counts at its start and serves them to Inès of payments-team on <c>GET /api/traffic/counts</c>.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class TrafficCountsWalkingSkeletonTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string Counts = "/api/traffic/counts";
    private const string PaymentsToken = "fdy_5b0e9c71d4a2e83f2a";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    // Walking skeleton of S1_Inès voit additionnés les comptes de tous les appels de recette de refunds.create
    [Fact]
    public async Task S1_Walking_skeleton_the_team_space_shows_the_1240_calls_of_refunds_create_counted_by_the_replica()
    {
        var token = TestContext.Current.CancellationToken;
        infrastructure.Microcks.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/traffic-counts/acme-payments-2.3.0.yaml"));
        infrastructure.Microcks.ImportAsSecondaryArtifact(SharedInfrastructure.Simulation("reference/traffic-counts/acme-payments-2.3.0-metadata.yaml"));
        var microcks = infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/');
        var volume = Directory.CreateTempSubdirectory("foundry-traffic-counts-");
        try
        {
            using (var first = new CountsHost(microcks, volume.FullName))
            {
                using var started = first.CreateClient();
                var receiver = first.Services.GetRequiredService<OtlpReceiver>();
                using var exported = await ExportAsync(receiver, RefundCalls(1240), token);
                Assert.Equal(HttpStatusCode.OK, exported.StatusCode);
                await KeptAsync(receiver, token);
            }

            using var second = new CountsHost(microcks, volume.FullName);
            using var client = second.CreateClient();

            var (status, apis) = await CountsOnceSummed(client, token);

            Assert.Equal(HttpStatusCode.OK, status);
            Assert.Equal(JsonValueKind.Array, apis.ValueKind);
            var refunds = apis.EnumerateArray()
                .Where(api => api.GetProperty("apiName").GetString() == "acme-payments")
                .SelectMany(api => api.GetProperty("operations").EnumerateArray())
                .Where(operation => operation.GetProperty("operation").GetString() == "POST /refunds")
                .ToList();
            var created = Assert.Single(refunds);
            Assert.Equal(1240, created.GetProperty("calls").GetInt32());
        }
        finally
        {
            volume.Delete(recursive: true);
        }
    }

    /// <summary>The counts as the host serves them, once its projector summed the calls of refunds.create, or as they are after the patience of the test.</summary>
    private static async Task<(HttpStatusCode Status, JsonElement Apis)> CountsOnceSummed(HttpClient client, CancellationToken token)
    {
        var deadline = DateTimeOffset.UtcNow + Patience;
        while (true)
        {
            using var response = await client.GetAsync(Counts, token);
            var apis = response.StatusCode == HttpStatusCode.OK
                && JsonDocument.Parse(await response.Content.ReadAsStringAsync(token)).RootElement.TryGetProperty("apis", out var listed)
                    ? listed.Clone()
                    : default;
            var summed = apis.ValueKind == JsonValueKind.Array
                && apis.EnumerateArray().Any(api => api.GetProperty("apiName").GetString() == "acme-payments");
            if (summed || DateTimeOffset.UtcNow > deadline)
            {
                return (response.StatusCode, apis);
            }
            await Task.Delay(TimeSpan.FromMilliseconds(500), token);
        }
    }

    /// <summary>That many calls of refunds.create by the service refunds-svc, each in a trace of its own, in one OTLP export.</summary>
    private static byte[] RefundCalls(int count)
    {
        var scope = new ScopeSpans();
        for (var index = 1; index <= count; index++)
        {
            var number = index.ToString(CultureInfo.InvariantCulture);
            var span = new Span
            {
                Name = "POST /refunds",
                Kind = Span.Types.SpanKind.Server,
                TraceId = ByteString.CopyFrom(Convert.FromHexString(index.ToString("x32", CultureInfo.InvariantCulture))),
                SpanId = ByteString.CopyFrom(Convert.FromHexString(index.ToString("x16", CultureInfo.InvariantCulture))),
            };
            span.Attributes.Add(Text("http.request.method", "POST"));
            span.Attributes.Add(Text("url.path", "/refunds"));
            span.Attributes.Add(new KeyValue { Key = "http.response.status_code", Value = new AnyValue { IntValue = 201 } });
            span.Attributes.Add(Text("http.request.header.content-type", "application/json"));
            span.Attributes.Add(Text("http.request.body.content", "{\"paymentId\":\"pay_" + number + "\",\"amount\":" + number + "}"));
            scope.Spans.Add(span);
        }

        var resource = new Resource();
        resource.Attributes.Add(Text("service.name", "refunds-svc"));
        var resourceSpans = new ResourceSpans { Resource = resource };
        resourceSpans.ScopeSpans.Add(scope);
        var request = new ExportTraceServiceRequest();
        request.ResourceSpans.Add(resourceSpans);
        return request.ToByteArray();
    }

    private static KeyValue Text(string key, string value) => new() { Key = key, Value = new AnyValue { StringValue = value } };

    private static async Task<HttpResponseMessage> ExportAsync(OtlpReceiver receiver, byte[] body, CancellationToken token)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        using var request = new HttpRequestMessage(HttpMethod.Post, $"http://127.0.0.1:{receiver.Port}/v1/traces")
        {
            Version = HttpVersion.Version11,
            VersionPolicy = HttpVersionPolicy.RequestVersionExact,
            Content = new ByteArrayContent(body),
        };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/x-protobuf");
        request.Headers.Add("x-foundry-token", PaymentsToken);
        var answer = await http.SendAsync(request, token);
        await answer.Content.LoadIntoBufferAsync(token);
        return answer;
    }

    /// <summary>Waits until the exports answered are kept, at most 5 s.</summary>
    private static async Task KeptAsync(OtlpReceiver receiver, CancellationToken token)
    {
        var deadline = DateTimeOffset.UtcNow.AddSeconds(5);
        while (receiver.Exporting() > 0 && DateTimeOffset.UtcNow < deadline)
        {
            await Task.Delay(20, token);
        }
    }

    /// <summary>
    /// A replica of Foundry reading the shared Microcks anonymously, its decisions directory the volume the replicas share,
    /// Inès of payments-team its caller.
    /// </summary>
    private sealed class CountsHost(string microcks, string volume) : FoundryHost
    {
        protected override string? Groups => "payments-team";

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.microcks.url"] = microcks,
            ["foundry.microcks.timeout"] = "5s",
            ["foundry.decisions.directory"] = volume,
        };
    }
}
