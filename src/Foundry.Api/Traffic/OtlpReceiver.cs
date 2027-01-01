using System.Collections.Concurrent;
using System.Net;
using Foundry.Application.Design;
using Foundry.Application.Traffic;
using Foundry.Domain.SharedKernel;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.AspNetCore.Server.Kestrel.Transport.Sockets;
using Microsoft.Extensions.Options;

namespace Foundry.Api.Traffic;

/// <summary>
/// The OTLP receiver of Foundry (E2.1): a Kestrel server of its own, apart from the web page and its sign-in, with two
/// endpoints. On <c>foundry.otlp.http.port</c> (4318), HTTP/1.1 only, <c>POST /v1/traces</c> in the protobuf encoding of
/// OTLP (<c>application/x-protobuf</c>) or its JSON encoding (<c>application/json</c>), gzip or not, as any standard
/// Collector's <c>otlphttp</c> exporter sends it; on <c>foundry.otlp.grpc.port</c> (4317), HTTP/2 without TLS (and
/// HTTP/1.1, answered 415), the gRPC method <c>TraceService/Export</c>, as its <c>otlp</c> exporter calls it
/// (<see cref="OtlpGrpc"/>). The <c>x-foundry-token</c> header designates the team space (E2.7). Its input is untrusted
/// (<see cref="OtlpLimits"/>), the same bounds for both endpoints, which share them: before a byte of the body is read,
/// another path, 404 (<c>UNIMPLEMENTED</c>); another media type or encoding, 415; no declared <c>Content-Length</c>, 411;
/// one, or a gRPC message length, over the limit, 413 (<c>RESOURCE_EXHAUSTED</c>); no token or one no administrator
/// issued, 401 (<c>UNAUTHENTICATED</c>); more exports at once than allowed, or more bytes than the in-flight budget, in all
/// or for one team space (<see cref="OtlpSlots"/>), 429 with <c>Retry-After</c> (<c>UNAVAILABLE</c> with a
/// <c>RetryInfo</c>), so that the Collector retries. Its connections are bounded in number, per remote address and in how
/// long they may wait before a request (<see cref="OtlpConnections"/>). A body that does not arrive whole within the read
/// timeout, 408, its slot freed; a gzip body that inflates past its limit, or an export of more spans or attributes than
/// one may hold, 413; a payload that is not an OTLP export, 400. Its spans are queued (<see cref="IngestTracesUseCase"/>):
/// a full queue, 429, a team space that switched its reception off, 503 (E2.5), each with its delay. It answers as soon
/// as the export is queued, then keeps it off the request (<see cref="KeepQueuedTracesUseCase"/>), the export's bytes
/// reserved until then. It never answers 500 on what a sender sent. Every ten minutes, the replica counts the traffic it
/// received (<see cref="CountObservedTrafficUseCase"/>, under a replica name drawn at its start), then each team space
/// forgets the traffic its retention no longer keeps; a clean stop counts one last time, once the exports it accepted are
/// kept and after the pass under way, if any (FR-102, FR-103). The host may stop it twice at once (a test host stops it,
/// then the entry point it woke stops it again): it stops once, and every stop returns only once the last count is written,
/// so that whoever stopped it may remove the folder of its counts.
/// </summary>
internal sealed partial class OtlpReceiver(
    IngestTracesUseCase ingestTraces,
    KeepQueuedTracesUseCase keepQueuedTraces,
    ForgetExpiredTrafficUseCase forgetExpiredTraffic,
    CountObservedTrafficUseCase countObservedTraffic,
    ITrafficTokensGateway tokens,
    OtlpLimits limits,
    TimeProvider clock,
    ILoggerFactory loggers) : IHostedService, IAsyncDisposable
{
    private static readonly TimeSpan PassEvery = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan DrainAtMost = TimeSpan.FromSeconds(5);
    private const int MostHeaderBytes = 16_384;

    private readonly ILogger logger = loggers.CreateLogger<OtlpReceiver>();
    private readonly OtlpSlots slots = new(limits);
    private readonly OtlpConnections connections = new(limits, clock);
    private ListenOptions? httpEndpoint;
    private ListenOptions? grpcEndpoint;
    private KestrelServer? server;
    private ServiceProvider? services;
    private ITimer? housekeeping;
    private readonly ConcurrentDictionary<long, Task> keeping = new();
    private long kept;
    // Stryker disable once String : replaced at start by a name drawn at random, before anything reads it
    private string replica = string.Empty;
    private readonly Lock stopLock = new();
    private Task? stopped;
    private readonly SemaphoreSlim passGate = new(1, 1);
    // Disposed last, once nothing reads it (DisposeOnceAsync); its token is captured, so a late reader never touches the source.
    private readonly Lifetime lifetime = new();
    private Task? disposed;
    private bool countedLast;

    /// <summary>The port the HTTP receiver listens on, the one it was given unless it was 0.</summary>
    public int Port => BoundPort(httpEndpoint);

    /// <summary>The port the gRPC receiver listens on, the one it was given unless it was 0.</summary>
    public int GrpcPort => BoundPort(grpcEndpoint);

    /// <summary>The exports being read or queued now, for the tests of the slots.</summary>
    public int Exporting() => slots.Exporting();

    /// <summary>The connections open now, for the tests of the connections.</summary>
    public int Connections() => connections.Open();

    /// <summary>The connections closed because no request came within the read timeout, for the tests of the connections.</summary>
    public long ExpiredConnections() => connections.Expired();

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        // A Kestrel server built by hand, not a second host: a host built while a test's WebApplicationFactory listens for
        // the host of the entry point would be taken for it (the factory's listener is process wide).
        var serverLoggers = new OtlpLoggers(loggers);
        services = new ServiceCollection().AddSingleton<ILoggerFactory>(serverLoggers)
            .AddSingleton(typeof(ILogger<>), typeof(Logger<>)).BuildServiceProvider();
        var kestrel = new KestrelServerOptions
        {
            ApplicationServices = services,
            AddServerHeader = false,
            // The gRPC calls an HTTP/2 connection carries by prior knowledge keep their :scheme http (Http2PriorKnowledge).
            AllowAlternateSchemes = true,
        };
        kestrel.Limits.KeepAliveTimeout = 2 * limits.ReadTimeout;
        kestrel.Limits.MinRequestBodyDataRate = null;
        kestrel.Limits.MaxRequestHeadersTotalSize = MostHeaderBytes;
        kestrel.Limits.Http2.MaxStreamsPerConnection = limits.ConcurrentExports;
        httpEndpoint = Listen(kestrel, limits.Port, HttpProtocols.Http1);
        grpcEndpoint = Listen(kestrel, limits.GrpcPort, HttpProtocols.Http1AndHttp2);

        var started = new KestrelServer(Options.Create(kestrel), new SocketTransportFactory(Options.Create(new SocketTransportOptions()), serverLoggers), serverLoggers);
        await started.StartAsync(new OtlpApplication(Handle), cancellationToken);
        server = started;
        // Stryker disable once String : a name drawn at random, its dashes or not
        replica = Guid.NewGuid().ToString("N");
        housekeeping = clock.CreateTimer(state => _ = PassAsync(), null, PassEvery, PassEvery);
        // Stryker disable once Statement : a log, never asserted
        LogListening(logger, limits.Host, Port, OtlpRequest.Traces, GrpcPort);
    }

    /// <summary>Stops the receiver once: a stop asked while another runs returns with it, once the last count is written.</summary>
    public Task StopAsync(CancellationToken cancellationToken)
    {
        lock (stopLock)
        {
            return stopped ??= StopOnceAsync(cancellationToken);
        }
    }

    private async Task StopOnceAsync(CancellationToken cancellationToken)
    {
        housekeeping?.Dispose();
        if (server is not null)
        {
            await server.StopAsync(cancellationToken);
        }

        await DrainAsync(cancellationToken);
        await CountLastAsync(cancellationToken);
    }

    /// <summary>
    /// Waits, a few seconds at most, for the exports already answered to be kept, so that a stop does not lose what the
    /// receiver accepted; what is still queued after that is lost: the queue is in memory.
    /// </summary>
    private async Task DrainAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Task.WhenAll(keeping.Values).WaitAsync(DrainAtMost, cancellationToken);
        }
        catch (Exception notDrained) when (notDrained is TimeoutException or OperationCanceledException)
        {
            LogNotDrained(logger, keeping.Count);
        }
    }

    /// <summary>Disposes once: a second call, or one at the same time, returns with the first.</summary>
    public ValueTask DisposeAsync()
    {
        lock (stopLock)
        {
            return new ValueTask(disposed ??= DisposeOnceAsync());
        }
    }

    private async Task DisposeOnceAsync()
    {
        await lifetime.CancelAsync();
        if (housekeeping is not null)
        {
            await housekeeping.DisposeAsync();
        }

        server?.Dispose();
        if (services is not null)
        {
            await services.DisposeAsync();
        }

        // What reads the token or the gate is over before they go: the keeps (they end on the cancelled token) and the
        // pass under way (it holds the gate). If one is still running after the delay, they are left to the collector.
        if (await IdleAsync())
        {
            passGate.Dispose();
            lifetime.Dispose();
        }
    }

    private async Task<bool> IdleAsync()
    {
        // The drain has its own deadline: the lifetime is cancelled already.
        using var drain = new CancellationTokenSource(DrainAtMost);
        try
        {
            await Task.WhenAll(keeping.Values).WaitAsync(drain.Token);
        }
        catch (OperationCanceledException) when (!drain.IsCancellationRequested)
        {
            // A keep cancelled before it started: it is over.
        }
        catch (OperationCanceledException)
        {
            return false;
        }

        try
        {
            await passGate.WaitAsync(drain.Token);
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    private ListenOptions Listen(KestrelServerOptions kestrel, int port, HttpProtocols protocols)
    {
        ListenOptions? bound = null;
        kestrel.Listen(new IPEndPoint(IPAddress.Parse(limits.Host), port), endpoint =>
        {
            endpoint.Protocols = protocols;
            endpoint.Use(next => connection => connections.Opened(connection, next));
            if (protocols == HttpProtocols.Http1AndHttp2)
            {
                endpoint.Use(next => connection => Http2PriorKnowledge.Detect(connection, next));
            }

            bound = endpoint;
        });
        return bound!;
    }

    // Stryker disable once String : exception message of a port read before the start, a programming mistake no client sees
    private static int BoundPort(ListenOptions? endpoint) =>
        endpoint?.EndPoint is IPEndPoint bound ? bound.Port : throw new InvalidOperationException("The OTLP receiver is not started");

    private async Task Handle(HttpContext context)
    {
        connections.Requested(context);
        try
        {
            await (context.Connection.LocalPort == GrpcPort ? CallAsync(context) : ReceiveAsync(context));
        }
        finally
        {
            connections.Finished(context);
        }
    }

    private async Task ReceiveAsync(HttpContext context)
    {
        var request = context.Request;
        var refused = OtlpRequest.Refusal(request, limits, tokens, out var admitted);
        if (refused is not null || admitted is not { } teamSpace)
        {
            await (refused ?? OtlpAnswer.Unauthorized()).SendAsync(context, unread: true);
            return;
        }

        var reservation = OtlpRequest.Reservation(request, limits);
        if (!slots.Take(teamSpace, reservation))
        {
            await OtlpAnswer.Busy().SendAsync(context, unread: true);
            return;
        }

        var export = new Export(teamSpace, reservation, OtlpRequest.Header(request, OtlpRequest.TokenHeader), OtlpRequest.TraceEncodingOf(request)!.Value);
        var gzip = OtlpRequest.IsGzip(request);
        var inflationLimit = OtlpRequest.InflationLimit(request, limits);
        var unread = true;
        OtlpAnswer answer;
        try
        {
            var body = await OtlpRequest.BodyAsync(context, limits);
            unread = false;
            answer = await IngestAsync(export, body, gzip, inflationLimit, context.RequestAborted);
        }
        catch (OperationCanceledException aborted) when (context.RequestAborted.IsCancellationRequested)
        {
            answer = Abandoned(export, aborted);
        }
        catch (Exception failure)
        {
            answer = Answered(export, failure);
        }

        await answer.SendAsync(context, unread);
    }

    private async Task CallAsync(HttpContext context)
    {
        var request = context.Request;
        if (!OtlpGrpc.Http2(request))
        {
            await OtlpAnswer.Unsupported().SendAsync(context, unread: true);
            return;
        }

        var refused = OtlpGrpc.Refusal(request, tokens, out var admitted);
        if (refused is not null || admitted is not { } teamSpace)
        {
            await (refused ?? OtlpAnswer.Unauthorized()).SendGrpcAsync(context);
            return;
        }

        var token = OtlpRequest.Header(request, OtlpRequest.TokenHeader);
        OtlpGrpc.Frame frame;
        try
        {
            frame = await OtlpGrpc.PrefixAsync(context, limits, clock);
        }
        catch (Exception failure)
        {
            await Answer(failure, logger).SendGrpcAsync(context);
            return;
        }

        if (OtlpGrpc.Refusal(request, frame, limits) is { } refusedFrame)
        {
            await refusedFrame.SendGrpcAsync(context);
            return;
        }

        var reservation = OtlpGrpc.Reservation(frame, limits);
        if (!slots.Take(teamSpace, reservation))
        {
            await OtlpAnswer.Busy().SendGrpcAsync(context);
            return;
        }

        var export = new Export(teamSpace, reservation, token, TraceEncoding.Protobuf);
        OtlpAnswer answer;
        try
        {
            var message = await OtlpGrpc.MessageAsync(context, frame, clock);
            answer = await IngestAsync(export, message, frame.Compressed, OtlpGrpc.InflationLimit(frame, limits), context.RequestAborted);
        }
        catch (OperationCanceledException aborted) when (context.RequestAborted.IsCancellationRequested)
        {
            answer = Abandoned(export, aborted);
        }
        catch (Exception failure)
        {
            answer = Answered(export, failure);
        }

        await answer.SendGrpcAsync(context);
    }

    /// <summary>One export admitted: its team space, the bytes it reserved, its token and encoding.</summary>
    private sealed record Export(TeamSpaceId TeamSpace, long Reservation, string? Token, TraceEncoding Encoding);

    /// <summary>The export's spans read and queued; once queued, kept off the request, its reservation freed then.</summary>
    private async Task<OtlpAnswer> IngestAsync(Export export, byte[] body, bool gzip, long inflationLimit, CancellationToken cancellation)
    {
        await ingestTraces.IngestAsync(export.Token, export.Encoding, OtlpRequest.Payload(body, gzip, inflationLimit), cancellation);
        Keep(export);
        return OtlpAnswer.Accepted();
    }

    /// <summary>The answer to an export that was not queued, its reservation freed at once.</summary>
    private OtlpAnswer Answered(Export export, Exception failure)
    {
        slots.Release(export.TeamSpace, export.Reservation);
        return Answer(failure, logger);
    }

    /// <summary>The answer to an export its client aborted: its reservation freed at once, the exchange closed, not an error.</summary>
    private OtlpAnswer Abandoned(Export export, Exception failure)
    {
        slots.Release(export.TeamSpace, export.Reservation);
        return Closed(failure, logger);
    }

    /// <summary>
    /// Keeps the oldest queued export, then frees this export's reservation: one keeping per export queued, so that every
    /// reservation is freed once, failed or not.
    /// </summary>
    private void Keep(Export export)
    {
        var id = Interlocked.Increment(ref kept);
        var keepingOne = Task.Run(() => KeepOneAsync(export), lifetime.Token);
        keeping[id] = keepingOne;
        _ = keepingOne.ContinueWith(ended => Kept(id, export, ended), TaskScheduler.Default);
    }

    /// <summary>A keep cancelled by the stop before it started never ran: its reservation is freed here.</summary>
    private void Kept(long id, Export export, Task ended)
    {
        if (ended.IsCanceled)
        {
            slots.Release(export.TeamSpace, export.Reservation);
            LogNotKept(logger, new OperationCanceledException(lifetime.Token));
        }

        keeping.TryRemove(id, out _);
    }

    private async Task KeepOneAsync(Export export)
    {
        try
        {
            await keepQueuedTraces.KeepAsync(lifetime.Token);
        }
        catch (Exception failure)
        {
            slots.Release(export.TeamSpace, export.Reservation);
            LogNotKept(logger, failure);
            return;
        }

        slots.Release(export.TeamSpace, export.Reservation);
    }

    /// <summary>
    /// The pass every ten minutes: the replica counts what it received, then forgets what expired; none once the stop
    /// counted for the last time (disposing the timer does not wait for a pass under way, so the pass waits for the gate).
    /// </summary>
    private async Task PassAsync()
    {
        try
        {
            await passGate.WaitAsync(lifetime.Token);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        try
        {
            if (countedLast)
            {
                return;
            }

            await CountAsync(lifetime.Token);
            await ForgetExpiredAsync();
        }
        finally
        {
            passGate.Release();
        }
    }

    /// <summary>The last count of a clean stop, after the pass under way if any: no pass counts after it.</summary>
    private async Task CountLastAsync(CancellationToken cancellationToken)
    {
        await passGate.WaitAsync(cancellationToken);
        try
        {
            countedLast = true;
            await CountAsync(cancellationToken, last: true);
        }
        finally
        {
            passGate.Release();
        }
    }

    /// <summary>One counting pass of this replica; a failure is logged, never thrown.</summary>
    private async Task CountAsync(CancellationToken cancellationToken, bool last = false)
    {
        var pass = PassId.New();
        try
        {
            await countObservedTraffic.HandleAsync(new CountObservedTrafficCommand(replica, pass, last), cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The periodic pass under the lifetime is silent when the receiver stops or is disposed; the last count is not.
            if (last)
            {
                LogLastNotCounted(logger);
            }
        }
        catch (Exception failure)
        {
            LogNotCounted(logger, pass.Value, failure);
        }
    }

    private async Task ForgetExpiredAsync()
    {
        try
        {
            await forgetExpiredTraffic.ForgetAsync(lifetime.Token);
        }
        catch (OperationCanceledException) when (lifetime.Token.IsCancellationRequested)
        {
            // The receiver stops or is disposed under the pass: nothing expired is reported as not forgotten.
        }
        catch (Exception failure)
        {
            LogNotForgotten(logger, failure);
        }
    }

    /// <summary>The answer to an export that failed: each refusal its status, an unexpected failure 503, never 500.</summary>
    internal static OtlpAnswer Answer(Exception failure, ILogger logger) => failure switch
    {
        TrafficTokenRefusedException => OtlpAnswer.Unauthorized(),
        TrafficQueueFullException => OtlpAnswer.Busy((long)TrafficQueueFullException.RetryAfter.TotalSeconds),
        TrafficReceptionSwitchedOffException => OtlpAnswer.SwitchedOff((long)TrafficReceptionSwitchedOffException.RetryAfter.TotalSeconds),
        PayloadTooLargeException or TracesTooLargeException => OtlpAnswer.TooLarge(),
        ReadTimeoutException => OtlpAnswer.Timeout(),
        ReadClosedException => Closed(failure, logger),
        NotOneMessageException => OtlpAnswer.BadRequest("Not one whole OTLP export message"),
        TracesNotReadableException or IOException or InvalidDataException => OtlpAnswer.BadRequest("Not an OTLP trace export"),
        _ => Unexpected(failure, logger),
    };

    private static OtlpAnswer Closed(Exception failure, ILogger logger)
    {
        LogClosed(logger, failure);
        return OtlpAnswer.Timeout();
    }

    private static OtlpAnswer Unexpected(Exception failure, ILogger logger)
    {
        LogNotReceived(logger, failure);
        return OtlpAnswer.Unavailable();
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "OTLP receiver listening on {Host}:{Port}{Path} (HTTP) and port {GrpcPort} (gRPC)")]
    private static partial void LogListening(ILogger logger, string host, int port, string path, int grpcPort);

    [LoggerMessage(Level = LogLevel.Warning, Message = "A queued OTLP export was not kept")]
    private static partial void LogNotKept(ILogger logger, Exception failure);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Exports} answered OTLP exports not kept before the receiver stopped")]
    private static partial void LogNotDrained(ILogger logger, int exports);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Received traffic not counted in the pass {PassId}")]
    private static partial void LogNotCounted(ILogger logger, Guid passId, Exception failure);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The last traffic count was cancelled at stop: the receptions since the last pass were not counted")]
    private static partial void LogLastNotCounted(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Expired traffic not forgotten")]
    private static partial void LogNotForgotten(ILogger logger, Exception failure);

    [LoggerMessage(Level = LogLevel.Debug, Message = "OTLP export closed or reset by its sender")]
    private static partial void LogClosed(ILogger logger, Exception failure);

    [LoggerMessage(Level = LogLevel.Error, Message = "OTLP export not received")]
    private static partial void LogNotReceived(ILogger logger, Exception failure);

    /// <summary>The stop signal: its token read once at construction, so that it stays readable after the source is disposed.</summary>
    private sealed class Lifetime : IDisposable
    {
        private readonly CancellationTokenSource source = new();

        public Lifetime() => Token = source.Token;

        public CancellationToken Token { get; }

        public Task CancelAsync() => source.CancelAsync();

        public void Dispose() => source.Dispose();
    }
}

/// <summary>The receiver's requests, each answered by its handler, with no middleware.</summary>
internal sealed class OtlpApplication(RequestDelegate handle) : IHttpApplication<HttpContext>
{
    public HttpContext CreateContext(IFeatureCollection contextFeatures) => new DefaultHttpContext(contextFeatures);

    public Task ProcessRequestAsync(HttpContext context) => handle(context);

    public void DisposeContext(HttpContext context, Exception? exception)
    {
    }
}
