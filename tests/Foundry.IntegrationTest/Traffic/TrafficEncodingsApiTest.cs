using System.Net;
using System.Text;
using static Foundry.IntegrationTest.Traffic.OtlpExports;

namespace Foundry.IntegrationTest.Traffic;

/// <summary>
/// The OTLP receiver in its three encodings (E2.1, E2.5; FR-201, FR-205): the same read of Eclair exported by gRPC on its
/// own port, by HTTP/protobuf and by HTTP/JSON gives three identical exchanges; a team space that switched its reception off
/// refuses every encoding with a retry delay past a Collector's retries, and keeps nothing; untrusted gRPC and JSON input is
/// refused without a 500, nor a gRPC <c>INTERNAL</c> or <c>UNKNOWN</c> (what <c>/api/traffic</c> would show read from the
/// exchange log).
/// </summary>
[Collection(OtlpReceiverTests.Name)]
public sealed class TrafficEncodingsApiTest(OtlpHost host)
{
    private const string Eclair = "/pastry/Eclair-in-three-encodings";

    // AC-01 — Trois encodages, un seul échange (FR-201)
    [Fact]
    public async Task AC01_the_same_read_of_eclair_by_grpc_http_protobuf_and_http_json_gives_three_identical_exchanges()
    {
        var eclair = Export([new ServerCall("GET", Eclair, 200, """{"name":"Eclair","price":3.2}""")], 2);

        var grpc = await GrpcAsync(PaymentsToken, GrpcExports.Framed(eclair));
        Assert.Equal((200, GrpcExports.Ok, 5), (grpc.HttpStatus, grpc.GrpcStatus, grpc.Body.Length));
        Assert.Equal(200, (int)(await ExportAsync(host, PaymentsToken, eclair)).StatusCode);
        var json = await PostAsync(host, "/v1/traces", JsonOf(eclair), "Content-Type", OtlpExports.Json, "x-foundry-token", PaymentsToken);
        Assert.Equal((200, "{}", OtlpExports.Json), ((int)json.StatusCode, await json.Content.ReadAsStringAsync(TestContext.Current.CancellationToken), ContentType(json)));
        await KeptAsync(host);

        var exchanges = ReceivedTraffic.OfPath(host, Eclair);
        Assert.Equal(3, exchanges.Count);
        Assert.Single(exchanges.Distinct());
        Assert.Equal(("GET", 200, """{"name":"Eclair","price":3.2}"""), (exchanges[0].Method, exchanges[0].Status, exchanges[0].ResponseBody));
    }

    // E2.1: what a Collector sends by default over gRPC and JSON, gzip
    [Fact]
    public async Task A_gzip_export_is_received_by_grpc_and_by_http_json()
    {
        var before = ReceivedTraffic.Exchanges(host);

        var session = Session();
        var gzip = Gzip(session);
        Assert.Equal(GrpcExports.Ok, (await GrpcAsync(PaymentsToken, GrpcExports.Framed(true, gzip.Length, gzip), "grpc-encoding", "gzip")).GrpcStatus);
        Assert.Equal(200, (int)(await PostAsync(host, "/v1/traces", Gzip(JsonOf(session)), "Content-Type", OtlpExports.Json, "Content-Encoding", "gzip", "x-foundry-token", PaymentsToken)).StatusCode);
        await KeptAsync(host);

        Assert.Equal(before + 24, ReceivedTraffic.Exchanges(host));
    }

    // AC-03 — Collecte coupée sans effet (FR-205): every encoding refused, with a retry delay past a Collector's 300 s of
    // retries, nothing kept
    [Fact]
    public async Task AC03_a_team_space_that_switched_its_reception_off_refuses_every_encoding_and_keeps_nothing()
    {
        var session = Session();

        var grpc = await GrpcAsync(PausedToken, GrpcExports.Framed(session));
        Assert.Equal((200, GrpcExports.Unavailable), (grpc.HttpStatus, grpc.GrpcStatus));
        var details = grpc.Details!;
        Assert.Contains("type.googleapis.com/google.rpc.RetryInfo", Encoding.Latin1.GetString(details), StringComparison.Ordinal);
        // RetryInfo { retry_delay: Duration { seconds: 3600 } }
        Assert.True(GrpcExports.Contains(details, [0x0A, 0x03, 0x08, 0x90, 0x1C]), Convert.ToHexString(details));

        var protobuf = await ExportAsync(host, PausedToken, session);
        var json = await PostAsync(host, "/v1/traces", JsonOf(session), "Content-Type", OtlpExports.Json, "x-foundry-token", PausedToken);
        foreach (var refused in new[] { protobuf, json })
        {
            Assert.Equal((503, "3600"), ((int)refused.StatusCode, RetryAfter(refused)));
            Assert.NotEmpty(await refused.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        }

        Assert.NotEmpty(grpc.Message);

        Assert.Equal(0, ReceivedTraffic.Exchanges(host, "paused-team"));
    }

    // AC-03, §11 Innocuité: a switched-off team space's export is refused before its payload is inflated, the payload
    // never read: a gzip bomb, which would answer 413 once inflated, answers 503 with the delay
    [Fact]
    public async Task AC03_a_gzip_bomb_sent_to_a_team_space_that_switched_its_reception_off_is_refused_unread_with_the_delay()
    {
        var bomb = Gzip(Export([new ServerCall("GET", "/pastry/Baba", 200, new string('a', 9 * 1024 * 1024))], 0));

        var http = await PostAsync(host, "/v1/traces", bomb, "Content-Type", Protobuf, "Content-Encoding", "gzip", "x-foundry-token", PausedToken);
        Assert.Equal((503, "3600"), ((int)http.StatusCode, RetryAfter(http)));
        var grpc = await GrpcAsync(PausedToken, GrpcExports.Framed(true, bomb.Length, bomb), "grpc-encoding", "gzip");
        Assert.Equal(GrpcExports.Unavailable, grpc.GrpcStatus);
        // RetryInfo { retry_delay: Duration { seconds: 3600 } }
        Assert.True(GrpcExports.Contains(grpc.Details!, [0x0A, 0x03, 0x08, 0x90, 0x1C]), Convert.ToHexString(grpc.Details!));
        Assert.Equal(413, (int)(await PostAsync(host, "/v1/traces", bomb, "Content-Type", Protobuf, "Content-Encoding", "gzip", "x-foundry-token", PaymentsToken)).StatusCode);
    }

    // Untrusted gRPC input: each refused with its status, never INTERNAL nor UNKNOWN
    [Fact]
    public async Task Untrusted_grpc_calls_are_refused_with_their_status()
    {
        var session = Session();
        var bomb = Gzip(Export([new ServerCall("GET", "/pastry/Baba", 200, new string('a', 9 * 1024 * 1024))], 0));

        Assert.Equal(GrpcExports.Unauthenticated, (await GrpcAsync("fdy_unknown0000000000", GrpcExports.Framed(session))).GrpcStatus);
        Assert.Equal(GrpcExports.Unauthenticated, (await GrpcAsync(null, GrpcExports.Framed(session))).GrpcStatus);
        Assert.Equal(GrpcExports.InvalidArgument, (await GrpcAsync(PaymentsToken, GrpcExports.Framed(Encoding.UTF8.GetBytes("not a protobuf export")))).GrpcStatus);
        Assert.Equal(GrpcExports.ResourceExhausted, (await GrpcAsync(PaymentsToken, GrpcExports.Framed(false, 5L * 1024 * 1024, []))).GrpcStatus);
        Assert.Equal(GrpcExports.ResourceExhausted, (await GrpcAsync(PaymentsToken, GrpcExports.Framed(true, bomb.Length, bomb), "grpc-encoding", "gzip")).GrpcStatus);
        Assert.Equal(GrpcExports.InvalidArgument, (await GrpcAsync(PaymentsToken, GrpcExports.Framed(true, bomb.Length, bomb))).GrpcStatus);
        Assert.Equal(GrpcExports.Unimplemented, (await GrpcAsync(PaymentsToken, GrpcExports.Framed(session), "grpc-encoding", "snappy")).GrpcStatus);
        Assert.Equal(GrpcExports.InvalidArgument, (await GrpcAsync(PaymentsToken, [.. GrpcExports.Framed(session), .. GrpcExports.Framed(session)])).GrpcStatus);
        Assert.Equal(GrpcExports.InvalidArgument, (await GrpcAsync(PaymentsToken, GrpcExports.Framed(false, session.Length, session[..10]))).GrpcStatus);
        Assert.Equal(GrpcExports.InvalidArgument, (await GrpcAsync(PaymentsToken, new byte[2])).GrpcStatus);
    }

    // Untrusted gRPC input: a call in HTTP/1.1 is answered 415 and its connection closed, its export never read
    [Fact]
    public async Task A_grpc_call_in_http_1_1_is_refused_415_unread()
    {
        var before = ReceivedTraffic.Exchanges(host);

        var answer = await PostAsync(host, host.Receiver.GrpcPort, GrpcExports.Export, GrpcExports.Framed(Session()), "Content-Type", "application/grpc", "x-foundry-token", PaymentsToken);
        await KeptAsync(host);

        Assert.Equal((415, true), ((int)answer.StatusCode, answer.Headers.ConnectionClose));
        Assert.Equal(before, ReceivedTraffic.Exchanges(host));
    }

    // Untrusted gRPC input, M1: a call whose prefix, or message, stops coming is answered DEADLINE_EXCEEDED once the read
    // timeout (2 s in tests) passes; one whose prefix declares too large a message is refused as soon as the prefix comes,
    // the rest never awaited
    [Fact]
    public async Task A_grpc_call_that_stalls_is_answered_deadline_exceeded_and_one_declaring_too_much_at_once()
    {
        var session = Session();

        var answers = await Task.WhenAll(
            HeldCallAsync(GrpcExports.Framed(session)[..2]),
            HeldCallAsync(GrpcExports.Framed(false, session.Length, session[..10])),
            HeldCallAsync(GrpcExports.Framed(false, 5L * 1024 * 1024, [])));

        Assert.Equal([DeadlineExceeded, DeadlineExceeded, GrpcExports.ResourceExhausted], answers);
    }

    // E2.1, §11 Innocuité: the gzip header is read at once, before the reception of the team space is: a body that is not
    // gzip, or whose header is cut, is refused 400 even by a switched-off team space; a whole header, its extra field and
    // its CRC with it, reaches the switch, and is received by a team space that receives
    [Fact]
    public async Task The_gzip_header_is_read_before_the_reception_of_the_team_space()
    {
        var before = ReceivedTraffic.Exchanges(host);
        var gzip = Gzip(Session());
        byte[] notGzip = [0x1f, 0x8c, .. gzip[2..]];
        byte[] extraAndCrc = WithExtraFieldAndCrc(gzip);

        var answered = new List<int>();
        foreach (var (token, body) in new[] { (PausedToken, notGzip), (PausedToken, gzip[..7]), (PausedToken, gzip[..10]), (PausedToken, extraAndCrc), (PaymentsToken, extraAndCrc) })
        {
            answered.Add((int)(await PostAsync(host, "/v1/traces", body, "Content-Type", Protobuf, "Content-Encoding", "gzip", "x-foundry-token", token)).StatusCode);
        }

        Assert.Equal([400, 400, 503, 503, 200], answered);
        Assert.Equal(before + 12, ReceivedTraffic.Exchanges(host));
    }

    // Untrusted gRPC input, §11 Innocuité: a client that opens a call, sends part of its message and resets it, then keeps
    // its connection alive with PINGs, still has it closed once the read timeout (2 s in tests) passes without a request,
    // before the idle timeout (4 s) would
    [Fact]
    public async Task A_connection_whose_call_was_reset_is_closed_after_the_read_timeout_despite_its_pings()
    {
        var closed = new TaskCompletionSource<DateTimeOffset>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var client = GrpcExports.Client(new SocketsHttpHandler
        {
            KeepAlivePingDelay = TimeSpan.FromSeconds(1),
            KeepAlivePingTimeout = TimeSpan.FromSeconds(10),
            KeepAlivePingPolicy = HttpKeepAlivePingPolicy.Always,
            ConnectCallback = async (context, cancellation) =>
            {
                var socket = new System.Net.Sockets.Socket(System.Net.Sockets.SocketType.Stream, System.Net.Sockets.ProtocolType.Tcp);
                await socket.ConnectAsync(context.DnsEndPoint, cancellation);
                return new WatchedStream(new System.Net.Sockets.NetworkStream(socket, ownsSocket: true), () => closed.TrySetResult(DateTimeOffset.UtcNow));
            },
        });
        var partial = new PartialContent(GrpcExports.Framed(false, 1_000, new byte[10]));
        using var reset = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        using var call = GrpcExports.Call(host.Receiver.GrpcPort, PaymentsToken, partial);
        var sent = client.SendAsync(call, reset.Token);
        await partial.Written.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        await Task.Delay(200, TestContext.Current.CancellationToken);
        var resetAt = DateTimeOffset.UtcNow;
        await reset.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => sent);

        var gone = await closed.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        Assert.True(gone - resetAt < TimeSpan.FromMilliseconds(3_500), $"closed {gone - resetAt} after the reset");
    }

    // Untrusted JSON input: what is not an OTLP export 400, a gzip bomb 413
    [Fact]
    public async Task Untrusted_json_is_refused_without_a_500()
    {
        var bomb = Gzip(JsonOf(Export([new ServerCall("GET", "/pastry/Baba", 200, new string('a', 9 * 1024 * 1024))], 0)));

        foreach (var notAnExport in new[] { "not json", "[]", """{"resourceSpans":{}}""", new string('[', 64) + new string(']', 64) })
        {
            Assert.Equal(400, (int)(await PostAsync(host, "/v1/traces", Encoding.UTF8.GetBytes(notAnExport), "Content-Type", OtlpExports.Json, "x-foundry-token", PaymentsToken)).StatusCode);
        }

        Assert.Equal(413, (int)(await PostAsync(host, "/v1/traces", bomb, "Content-Type", OtlpExports.Json, "Content-Encoding", "gzip", "x-foundry-token", PaymentsToken)).StatusCode);
    }

    private const int DeadlineExceeded = 4;

    private Task<GrpcExports.Answer> GrpcAsync(string? token, byte[] body, params string[] headers) =>
        GrpcExports.ExportAsync(host.Receiver.GrpcPort, token, body, headers);

    /// <summary>The gRPC status of a call of payments-team that sends these bytes, then holds until it is answered.</summary>
    private async Task<int> HeldCallAsync(byte[] first)
    {
        using var client = GrpcExports.Client();
        using var call = GrpcExports.Call(host.Receiver.GrpcPort, PaymentsToken, new HeldContent(first));
        using var answer = await client.SendAsync(call, HttpCompletionOption.ResponseHeadersRead, TestContext.Current.CancellationToken);
        return int.Parse(answer.Headers.GetValues("grpc-status").Single(), System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// The same gzip with a header that flags an extra field (two bytes) and its CRC: the low 16 bits of the CRC-32 of the
    /// header before it (RFC 1952).
    /// </summary>
    private static byte[] WithExtraFieldAndCrc(byte[] gzip)
    {
        byte[] header = [0x1f, 0x8b, 8, 4 | 2, 0, 0, 0, 0, 0, 255, 2, 0, 0xAB, 0xCD];
        var crc = Crc32(header);
        return [.. header, (byte)(crc & 0xff), (byte)((crc >> 8) & 0xff), .. gzip.AsSpan(10)];
    }

    private static uint Crc32(byte[] bytes)
    {
        var crc = 0xffffffffu;
        foreach (var value in bytes)
        {
            crc ^= value;
            for (var bit = 0; bit < 8; bit++)
            {
                crc = (crc & 1) == 1 ? (crc >> 1) ^ 0xedb88320u : crc >> 1;
            }
        }

        return ~crc;
    }

    /// <summary>A body that sends these bytes, then nothing more until its call is cancelled.</summary>
    private sealed class PartialContent(byte[] bytes) : HttpContent
    {
        private readonly TaskCompletionSource written = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task Written => written.Task;

        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) =>
            SerializeToStreamAsync(stream, context, CancellationToken.None);

        protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? context, CancellationToken cancellationToken)
        {
            await stream.WriteAsync(bytes, cancellationToken);
            await stream.FlushAsync(cancellationToken);
            written.TrySetResult();
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }

        protected override bool TryComputeLength(out long length)
        {
            length = 0;
            return false;
        }
    }

    /// <summary>The connection's stream, telling when the server closes it (a read that ends or fails).</summary>
    private sealed class WatchedStream(Stream inner, Action closed) : Stream
    {
        public override bool CanRead => inner.CanRead;

        public override bool CanSeek => false;

        public override bool CanWrite => inner.CanWrite;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            try
            {
                var read = await inner.ReadAsync(buffer, cancellationToken);
                if (read == 0)
                {
                    closed();
                }

                return read;
            }
            catch (IOException)
            {
                closed();
                throw;
            }
        }

        public override int Read(byte[] buffer, int offset, int count) => ReadAsync(buffer.AsMemory(offset, count)).AsTask().GetAwaiter().GetResult();

        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default) => inner.WriteAsync(buffer, cancellationToken);

        public override void Write(byte[] buffer, int offset, int count) => inner.Write(buffer, offset, count);

        public override Task FlushAsync(CancellationToken cancellationToken) => inner.FlushAsync(cancellationToken);

        public override void Flush() => inner.Flush();

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                inner.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
