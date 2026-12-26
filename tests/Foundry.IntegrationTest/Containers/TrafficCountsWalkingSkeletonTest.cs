using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Foundry.Api.Traffic;
using Foundry.IntegrationTest.Api;
using Google.Protobuf;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OpenTelemetry.Proto.Collector.Trace.V1;
using OpenTelemetry.Proto.Common.V1;
using OpenTelemetry.Proto.Resource.V1;
using OpenTelemetry.Proto.Trace.V1;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The traffic counts (EP-001-S09, FR-102, FR-103) through the production wiring, against the shared Microcks of the run:
/// acme-payments 2.3.0 imported with the label that binds the flow refunds-svc to it; a first host receives the calls of
/// refunds.create of S1 on its OTLP receiver with the token of payments-team, each row at the time S1 gives it on the
/// host's fixed clock, then stops cleanly at the time of the last call; a second host, on the same shared volume, its clock
/// fixed at the time Inès opens her team space, sums the counts at its start and serves them to Inès of payments-team on
/// <c>GET /api/traffic/counts</c>. Every value of the traffic it sends or expects is one of S1 or of its Background; the
/// token of payments-team (that of the test tokens file) and the media types of the OTLP export
/// (<c>application/x-protobuf</c>) and of the bodies (<c>application/json</c>) are wiring of the reception, which S1 does
/// not name.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class TrafficCountsWalkingSkeletonTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string Counts = "/api/traffic/counts";
    private const string PaymentsToken = "fdy_5b0e9c71d4a2e83f2a";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    /// <summary>The calls of refunds.create S1 receives: when, how many, and the paymentId, reason and amount each carries.</summary>
    private static readonly (DateTimeOffset At, int Calls, string Payment, string? Reason, int Amount)[] Received =
    [
        (At(2026, 12, 2, 10, 15), 60, "pay_31Fz9c", null, 2500),
        (At(2026, 12, 5, 14, 0), 1177, "pay_31Fz9c", "requested_by_customer", 2500),
        (At(2026, 12, 9, 10, 0), 3, "pay_31Fz9c", "requested_by_customer", 100001),
    ];

    /// <summary>When Inès opens the team space of payments-team in S1.</summary>
    private static readonly DateTimeOffset Opened = At(2026, 12, 9, 10, 30);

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
            var firstClock = new SetClock(Received[0].At);
            using (var first = new CountsHost(microcks, volume.FullName, firstClock))
            {
                using var started = first.CreateClient();
                var receiver = first.Services.GetRequiredService<OtlpReceiver>();
                var trace = 0;
                foreach (var (at, calls, payment, reason, amount) in Received)
                {
                    firstClock.Now = at;
                    using var exported = await ExportAsync(receiver, RefundCalls(calls, payment, reason, amount, trace), token);
                    trace += calls;
                    Assert.Equal(HttpStatusCode.OK, exported.StatusCode);
                    await KeptAsync(receiver, token);
                }
            }

            using var second = new CountsHost(microcks, volume.FullName, new SetClock(Opened));
            using var client = second.CreateClient();

            var (status, apis) = await CountsOnceSummed(client, token);

            Assert.Equal(HttpStatusCode.OK, status);
            Assert.Equal(JsonValueKind.Array, apis.ValueKind);
            Assert.Equal(1240, CallsOfRefunds(apis));
        }
        finally
        {
            volume.Delete(recursive: true);
        }
    }

    /// <summary>
    /// The counts as the host serves them, once its projector summed calls of refunds.create (a number of calls, more than
    /// none), or as they are after the patience of the test: the team space lists the operations of the contract before any
    /// sum, so a listed API is not yet a summed one.
    /// </summary>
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
            if (CallsOfRefunds(apis) > 0 || DateTimeOffset.UtcNow > deadline)
            {
                return (response.StatusCode, apis);
            }
            await Task.Delay(TimeSpan.FromMilliseconds(500), token);
        }
    }

    /// <summary>The calls the team space shows for refunds.create of acme-payments, « POST /refunds »; none while it shows no number.</summary>
    private static int? CallsOfRefunds(JsonElement apis) =>
        apis.ValueKind != JsonValueKind.Array
            ? null
            : apis.EnumerateArray()
                .Where(api => api.GetProperty("apiName").GetString() == "acme-payments")
                .SelectMany(api => api.GetProperty("operations").EnumerateArray())
                .Where(operation => operation.GetProperty("operation").GetString() == "POST /refunds")
                .Select(operation => operation.TryGetProperty("calls", out var calls) && calls.ValueKind == JsonValueKind.Number ? calls.GetInt32() : (int?)null)
                .FirstOrDefault();

    /// <summary>
    /// That many calls of refunds.create, « POST /refunds » answered 201, by the service refunds-svc, each in a trace of its
    /// own after the traces already sent, in one OTLP export, each body carrying that paymentId, that reason (none when null) and that amount.
    /// </summary>
    private static byte[] RefundCalls(int count, string payment, string? reason, int amount, int tracesBefore)
    {
        var body = "{\"paymentId\":\"" + payment + "\""
            + (reason is null ? string.Empty : ",\"reason\":\"" + reason + "\"")
            + ",\"amount\":" + amount.ToString(CultureInfo.InvariantCulture) + "}";
        var scope = new ScopeSpans();
        for (var trace = tracesBefore + 1; trace <= tracesBefore + count; trace++)
        {
            var span = new Span
            {
                Name = "POST /refunds",
                Kind = Span.Types.SpanKind.Server,
                TraceId = ByteString.CopyFrom(Convert.FromHexString(trace.ToString("x32", CultureInfo.InvariantCulture))),
                SpanId = ByteString.CopyFrom(Convert.FromHexString(trace.ToString("x16", CultureInfo.InvariantCulture))),
            };
            span.Attributes.Add(Text("http.request.method", "POST"));
            span.Attributes.Add(Text("url.path", "/refunds"));
            span.Attributes.Add(new KeyValue { Key = "http.response.status_code", Value = new AnyValue { IntValue = 201 } });
            span.Attributes.Add(Text("http.request.header.content-type", "application/json"));
            span.Attributes.Add(Text("http.request.body.content", body));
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

    private static DateTimeOffset At(int year, int month, int day, int hour, int minute) => new(year, month, day, hour, minute, 0, TimeSpan.Zero);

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
    /// Inès of payments-team its caller, its clock the one the test sets (never the clock of the machine).
    /// </summary>
    private sealed class CountsHost(string microcks, string volume, SetClock clock) : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Assigned => new Dictionary<string, string> { ["acme-payments"] = "payments-team" };

        protected override string? Groups => "payments-team";

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.microcks.url"] = microcks,
            ["foundry.microcks.timeout"] = "5s",
            ["foundry.decisions.directory"] = volume,
        };

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton<TimeProvider>(clock)));
        }
    }

    /// <summary>A fixed clock the test moves from one time of S1 to the next.</summary>
    private sealed class SetClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
