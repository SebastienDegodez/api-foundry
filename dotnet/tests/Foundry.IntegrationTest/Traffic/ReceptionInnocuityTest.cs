using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Trace;
using static Foundry.IntegrationTest.Traffic.OtlpExports;

namespace Foundry.IntegrationTest.Traffic;

/// <summary>
/// Collection off the request's path, switched off without effect (E2.5, NFR-003; FR-205, AC-03): an application
/// instrumented with the OpenTelemetry SDK, as a team's service is, answers its requests while it exports its server spans
/// in gRPC to Foundry. A short load measures its response times without Foundry, exporting to a team space that receives,
/// and exporting to one that switched its reception off: they stay the same, the export of the switched-off team space is
/// refused, and nothing of it is kept (Java: <c>ReceptionInnocuityIT</c>).
/// </summary>
[Collection(OtlpReceiverTests.Name)]
public sealed class ReceptionInnocuityTest(OtlpHost host)
{
    private const int Requests = 300;

    /// <summary>What a shared CI runner may add to the 95th percentile, export or not.</summary>
    private static readonly TimeSpan Tolerance = TimeSpan.FromMilliseconds(50);

    // AC-03 — Collecte coupée sans effet (FR-205, NFR-003)
    [Fact]
    public async Task AC03_the_response_times_of_the_observed_application_stay_the_same_with_foundry_receiving_or_switched_off()
    {
        var without = await Percentile95Async(new ActivitySource("pastry-untraced"));

        var receiving = new Exports(host, PaymentsToken);
        var withFoundry = await receiving.MeasureAsync();
        var switchedOff = new Exports(host, PausedToken);
        var withReceptionOff = await switchedOff.MeasureAsync();

        Assert.True(withFoundry <= without + Tolerance, $"{withFoundry} against {without}");
        Assert.True(withReceptionOff <= without + Tolerance, $"{withReceptionOff} against {without}");
        Assert.Equal([true], receiving.Results.Distinct());
        Assert.Equal([false], switchedOff.Results.Distinct());
        Assert.Equal(0, ReceivedTraffic.Exchanges(host, "paused-team"));
    }

    // AC-03 — Collecte coupée sans effet: Foundry itself answers the switched-off team space's Collector at once, never
    // holding its exports
    [Fact]
    public async Task AC03_foundry_answers_the_exports_of_a_switched_off_team_space_quickly()
    {
        var session = Session();
        // Warm-up, not measured: the first calls pay for the JIT and the first connections of both clients, which says
        // nothing of Foundry's answer.
        for (var index = 0; index < 5; index++)
        {
            await ExportAsync(host, PausedToken, session);
            await GrpcExports.ExportAsync(host.Receiver.GrpcPort, PausedToken, GrpcExports.Framed(session));
        }

        List<TimeSpan> answered = [];
        for (var index = 0; index < 20; index++)
        {
            var start = Stopwatch.GetTimestamp();
            Assert.Equal(503, (int)(await ExportAsync(host, PausedToken, session)).StatusCode);
            answered.Add(Stopwatch.GetElapsedTime(start));
            start = Stopwatch.GetTimestamp();
            Assert.Equal(GrpcExports.Unavailable, (await GrpcExports.ExportAsync(host.Receiver.GrpcPort, PausedToken, GrpcExports.Framed(session))).GrpcStatus);
            answered.Add(Stopwatch.GetElapsedTime(start));
        }

        answered.Sort();
        var percentile95 = answered[answered.Count * 95 / 100];
        Assert.True(percentile95 < Tolerance, $"p95 of Foundry's refusals: {percentile95}");
    }

    /// <summary>The application's exports to Foundry with one token, through the SDK's batch processor, and the result of each.</summary>
    private sealed class Exports(OtlpHost host, string token)
    {
        private readonly ConcurrentQueue<bool> results = new();

        public IEnumerable<bool> Results => results;

        public async Task<TimeSpan> MeasureAsync()
        {
            var name = "pastry-" + token;
            var grpc = new OtlpTraceExporter(new OtlpExporterOptions
            {
                Endpoint = new Uri($"http://{Loopback}:{host.Receiver.GrpcPort}"),
                Protocol = OtlpExportProtocol.Grpc,
                Headers = "x-foundry-token=" + token,
                TimeoutMilliseconds = 10_000,
            });
            using var provider = Sdk.CreateTracerProviderBuilder()
                .AddSource(name)
                .AddProcessor(new BatchActivityExportProcessor(new Recorded(grpc, results), scheduledDelayMilliseconds: 50))
                .Build();
            using var source = new ActivitySource(name);
            var measured = await Percentile95Async(source);
            provider.ForceFlush(30_000);
            return measured;
        }
    }

    /// <summary>An exporter that records whether each export succeeded.</summary>
    private sealed class Recorded(BaseExporter<Activity> inner, ConcurrentQueue<bool> results) : BaseExporter<Activity>
    {
        public override ExportResult Export(in Batch<Activity> batch)
        {
            var result = inner.Export(batch);
            results.Enqueue(result == ExportResult.Success);
            return result;
        }

        protected override bool OnShutdown(int timeoutMilliseconds) => inner.Shutdown(timeoutMilliseconds);

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                inner.Dispose();
            }

            base.Dispose(disposing);
        }
    }

    /// <summary>
    /// The 95th percentile of the response times of <see cref="Requests"/> reads of the application, each traced as an HTTP
    /// server span by this source.
    /// </summary>
    private static async Task<TimeSpan> Percentile95Async(ActivitySource tracer)
    {
        var port = FreePort();
        using var application = new HttpListener();
        application.Prefixes.Add($"http://{Loopback}:{port}/pastry/Eclair/");
        application.Start();
        using var stop = new CancellationTokenSource();
        var serving = Task.Run(() => ServeAsync(application, tracer), stop.Token);
        try
        {
            using var client = new HttpClient();
            List<TimeSpan> elapsed = [];
            for (var index = 0; index < Requests; index++)
            {
                var start = Stopwatch.GetTimestamp();
                using var answer = await client.GetAsync(new Uri($"http://{Loopback}:{port}/pastry/Eclair/"), TestContext.Current.CancellationToken);
                await answer.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);
                elapsed.Add(Stopwatch.GetElapsedTime(start));
                Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
            }

            elapsed.Sort();
            return elapsed[Requests * 95 / 100];
        }
        finally
        {
            application.Stop();
            await stop.CancelAsync();
            await serving.ContinueWith(_ => { }, TaskScheduler.Default);
        }
    }

    private static async Task ServeAsync(HttpListener application, ActivitySource tracer)
    {
        while (application.IsListening)
        {
            HttpListenerContext exchange;
            try
            {
                exchange = await application.GetContextAsync();
            }
            catch (Exception stopped) when (stopped is HttpListenerException or ObjectDisposedException or InvalidOperationException)
            {
                return;
            }

            using var span = tracer.StartActivity("GET /pastry/{name}", ActivityKind.Server);
            span?.SetTag("http.request.method", "GET");
            span?.SetTag("url.path", "/pastry/Eclair-innocuity");
            span?.SetTag("http.response.status_code", 200L);
            var body = Encoding.UTF8.GetBytes("""{"name":"Eclair","price":3.2}""");
            span?.SetTag("http.response.body.content", Encoding.UTF8.GetString(body));
            exchange.Response.StatusCode = 200;
            exchange.Response.ContentLength64 = body.Length;
            await exchange.Response.OutputStream.WriteAsync(body);
            exchange.Response.Close();
        }
    }

    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
