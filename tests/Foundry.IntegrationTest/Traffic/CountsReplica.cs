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

namespace Foundry.IntegrationTest.Traffic;

/// <summary>
/// One replica of Foundry for the traffic counts (EP-001-S09): the production wiring, reading the shared Microcks
/// anonymously, its decisions directory the volume the replicas share, Inès of payments-team its caller, its clock the
/// one the test moves. It receives the calls of refunds.create of acme-payments 2.3.0 from refunds-svc on its OTLP receiver
/// with the token of payments-team, and answers what the team space and the catalogue show.
/// </summary>
internal sealed class CountsReplica : FoundryHost
{
    protected override IReadOnlyDictionary<string, string> Assigned => new Dictionary<string, string> { ["acme-payments"] = "payments-team" };

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);
    private static int traces;

    private readonly string microcks;
    private readonly string volume;
    private HttpClient? client;

    public CountsReplica(string microcks, string volume, ManualClock clock)
    {
        this.microcks = microcks;
        this.volume = volume;
        Clock = clock;
    }

    public ManualClock Clock { get; }

    protected override string? Groups => "payments-team";

    protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
    {
        ["foundry.microcks.url"] = microcks,
        ["foundry.microcks.timeout"] = "5s",
        ["foundry.decisions.directory"] = volume,
    };

    /// <summary>The client of Inès, the replica started.</summary>
    public HttpClient Client => client ??= CreateClient();

    /// <summary>
    /// That many calls of refunds.create, « POST /refunds » answered 201, in one OTLP export, each carrying that request
    /// body and that response body (none when empty), kept by the replica once answered.
    /// </summary>
    public Task ReceiveAsync(int calls, string request, string response, CancellationToken token) =>
        PostAsync(Export(calls, request, response, caller: null), token);

    /// <summary>
    /// That many calls of refunds.create, « POST /refunds » answered 201, in one OTLP export that also holds, for each, the
    /// client span of the <paramref name="caller"/> service whose child the server span of refunds-svc is (FR-303).
    /// </summary>
    public Task ReceiveCalledByAsync(int calls, string caller, string request, CancellationToken token) =>
        PostAsync(Export(calls, request, string.Empty, caller), token);

    private async Task PostAsync(byte[] payload, CancellationToken token)
    {
        _ = Client;
        var receiver = Services.GetRequiredService<OtlpReceiver>();
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        using var export = new HttpRequestMessage(HttpMethod.Post, $"http://127.0.0.1:{receiver.Port}/v1/traces")
        {
            Version = HttpVersion.Version11,
            VersionPolicy = HttpVersionPolicy.RequestVersionExact,
            Content = new ByteArrayContent(payload),
        };
        export.Content.Headers.ContentType = new MediaTypeHeaderValue("application/x-protobuf");
        export.Headers.Add("x-foundry-token", OtlpExports.PaymentsToken);
        using var answer = await http.SendAsync(export, token);
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        var deadline = DateTimeOffset.UtcNow.AddSeconds(5);
        while (receiver.Exporting() > 0 && DateTimeOffset.UtcNow < deadline)
        {
            await Task.Delay(20, token);
        }
    }

    /// <summary>The JSON a route of the API answers Inès.</summary>
    public async Task<JsonElement> ReadAsync(string route, CancellationToken token)
    {
        using var response = await Client.GetAsync(route, token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync(token)).RootElement.Clone();
    }

    /// <summary>The text a route of the API answers Inès, whatever its status.</summary>
    public async Task<string> TextAsync(string route, CancellationToken token)
    {
        using var response = await Client.GetAsync(route, token);
        return await response.Content.ReadAsStringAsync(token);
    }

    /// <summary>
    /// The operation of acme-payments the team space shows once its calls reach that number, moving the clock of the
    /// replica ten minutes at a time (a pass of counts and of the projector each), or as it is after the patience.
    /// </summary>
    public async Task<JsonElement?> OperationOnceCountedAsync(string operation, int calls, CancellationToken token)
    {
        var deadline = DateTimeOffset.UtcNow + Patience;
        while (true)
        {
            var shown = Operation(await ReadAsync("/api/traffic/counts", token), operation);
            if (CallsOf(shown) == calls || DateTimeOffset.UtcNow > deadline)
            {
                return shown;
            }
            Clock.MoveTo(Clock.GetUtcNow() + TimeSpan.FromMinutes(10));
            await Task.Delay(TimeSpan.FromMilliseconds(300), token);
        }
    }

    /// <summary>The operation of acme-payments 2.3.0 the counts show; none when not shown.</summary>
    public static JsonElement? Operation(JsonElement counts, string operation) =>
        counts.GetProperty("apis").EnumerateArray()
            .Where(api => api.GetProperty("apiName").GetString() == "acme-payments" && api.GetProperty("apiVersion").GetString() == "2.3.0")
            .SelectMany(api => api.GetProperty("operations").EnumerateArray())
            .Where(shown => shown.GetProperty("operation").GetString() == operation)
            .Select(shown => (JsonElement?)shown)
            .FirstOrDefault();

    /// <summary>The calls an operation shows; none when it shows no number.</summary>
    public static int? CallsOf(JsonElement? operation) =>
        operation is { } shown && shown.TryGetProperty("calls", out var calls) && calls.ValueKind == JsonValueKind.Number ? calls.GetInt32() : null;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton<TimeProvider>(Clock)));
    }

    protected override void Dispose(bool disposing)
    {
        client?.Dispose();
        base.Dispose(disposing);
    }

    private static byte[] Export(int count, string request, string response, string? caller)
    {
        var scope = new ScopeSpans();
        var clients = new ScopeSpans();
        for (var call = 0; call < count; call++)
        {
            var trace = Interlocked.Increment(ref traces);
            var span = new Span
            {
                Name = "POST /refunds",
                Kind = Span.Types.SpanKind.Server,
                TraceId = ByteString.CopyFrom(Convert.FromHexString(trace.ToString("x32", CultureInfo.InvariantCulture))),
                SpanId = ByteString.CopyFrom(Convert.FromHexString(trace.ToString("x16", CultureInfo.InvariantCulture))),
            };
            if (caller is not null)
            {
                var client = new Span
                {
                    Name = "POST",
                    Kind = Span.Types.SpanKind.Client,
                    TraceId = span.TraceId,
                    SpanId = ByteString.CopyFrom(Convert.FromHexString((trace + 0x40000000L).ToString("x16", CultureInfo.InvariantCulture))),
                };
                client.Attributes.Add(Text("http.request.method", "POST"));
                client.Attributes.Add(Text("server.address", "payments.acme.internal"));
                clients.Spans.Add(client);
                span.ParentSpanId = client.SpanId;
            }

            span.Attributes.Add(Text("http.request.method", "POST"));
            span.Attributes.Add(Text("url.path", "/refunds"));
            span.Attributes.Add(new KeyValue { Key = "http.response.status_code", Value = new AnyValue { IntValue = 201 } });
            span.Attributes.Add(Text("http.request.header.content-type", "application/json"));
            span.Attributes.Add(Text("http.request.body.content", request));
            if (response.Length != 0)
            {
                span.Attributes.Add(Text("http.response.header.content-type", "application/json"));
                span.Attributes.Add(Text("http.response.body.content", response));
            }
            scope.Spans.Add(span);
        }

        var resource = new Resource();
        resource.Attributes.Add(Text("service.name", "refunds-svc"));
        var spans = new ResourceSpans { Resource = resource };
        spans.ScopeSpans.Add(scope);
        var export = new ExportTraceServiceRequest();
        export.ResourceSpans.Add(spans);
        if (caller is not null)
        {
            var calling = new Resource();
            calling.Attributes.Add(Text("service.name", caller));
            var called = new ResourceSpans { Resource = calling };
            called.ScopeSpans.Add(clients);
            export.ResourceSpans.Add(called);
        }

        return export.ToByteArray();
    }

    private static KeyValue Text(string key, string value) => new() { Key = key, Value = new AnyValue { StringValue = value } };
}
