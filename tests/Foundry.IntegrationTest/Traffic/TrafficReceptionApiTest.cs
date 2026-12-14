using System.Net.Sockets;
using System.Text;
using static Foundry.IntegrationTest.Traffic.OtlpExports;

namespace Foundry.IntegrationTest.Traffic;

/// <summary>
/// The OTLP receiver through HTTP (E2.1, E2.2, E2.7; FR-201, FR-202): the reception of the session, the body attributes a
/// team configured, the isolation of the team spaces, and the refusals of an untrusted input, none of them a 500 (the
/// candidates come with their route). The receiver keeps what every test sent: each test reads what its own export
/// changed.
/// </summary>
[Collection(OtlpReceiverTests.Name)]
public sealed class TrafficReceptionApiTest(OtlpHost host)
{
    private int Port => host.Receiver.Port;

    // AC-02 — Spans non HTTP ignorés, AC-03 — Alias d'attribut de corps (FR-202)
    [Fact]
    public async Task AC02_AC03_the_session_gives_twelve_exchanges_thirty_ignored_spans_and_one_incomplete_through_the_alias()
    {
        var before = ReceivedTraffic.History(host);

        Assert.Equal(200, (int)(await ExportAsync(host, PaymentsToken, Session())).StatusCode);

        var after = ReceivedTraffic.History(host);
        Assert.Equal(
            (12, 30, 1L),
            (after.Exchanges().Count - before.Exchanges().Count, after.IgnoredCount() - before.IgnoredCount(),
                after.Exchanges().IncompleteCount - before.Exchanges().IncompleteCount));
        var listener = await TrafficRoutes.Listener(host);
        Assert.Equal(
            ("""["http.response.body.content","response_body"]""", """["http.request.body.content"]""", 7),
            (listener.GetProperty("responseBodyAttributes").GetRawText(), listener.GetProperty("requestBodyAttributes").GetRawText(),
                listener.GetProperty("retentionDays").GetInt32()));
    }

    // E2.7: the token of the team space is shown masked, never whole, with the endpoint a Collector exports to
    [Fact]
    public async Task The_listener_shows_the_team_token_masked_and_the_endpoint_of_the_collector()
    {
        var listener = await TrafficRoutes.Listener(host);

        Assert.Equal("fdy_••••••••3f2a", listener.GetProperty("maskedToken").GetString());
        Assert.Equal("https://foundry.preprod.local:4318", listener.GetProperty("endpoint").GetString());
        Assert.Equal(
            """[{"name":"grpc","address":":4317","received":true},{"name":"http-protobuf","address":":4318 /v1/traces","received":true},{"name":"http-json","address":":4318 /v1/traces","received":true}]""",
            listener.GetProperty("protocols").GetRawText());
        Assert.DoesNotContain(PaymentsToken, listener.GetRawText(), StringComparison.Ordinal);
    }

    // §11 Isolation: what claims-team exports never reaches payments-team
    [Fact]
    public async Task An_export_with_the_token_of_another_team_never_reaches_payments_team()
    {
        var before = ReceivedTraffic.Exchanges(host);

        Assert.Equal(200, (int)(await ExportAsync(host, ClaimsToken, Session())).StatusCode);

        Assert.Equal(before, ReceivedTraffic.Exchanges(host));
    }

    // E2.1: what a standard Collector sends by default, gzip
    [Fact]
    public async Task A_gzip_export_is_received()
    {
        var before = ReceivedTraffic.Exchanges(host);

        var answer = await PostAsync(host, "/v1/traces", Gzip(Session()), "Content-Type", Protobuf, "Content-Encoding", "gzip", "x-foundry-token", PaymentsToken);

        Assert.Equal(200, (int)answer.StatusCode);
        Assert.Equal(before + 12, ReceivedTraffic.Exchanges(host));
    }

    // Error case — an unknown token: 401, nothing kept (E2.7)
    [Fact]
    public async Task An_export_without_token_or_with_an_unknown_one_is_refused_401_and_nothing_is_kept()
    {
        var before = ReceivedTraffic.Exchanges(host);

        Assert.Equal(401, (int)(await ExportAsync(host, "fdy_unknown0000000000", Session())).StatusCode);
        Assert.Equal(401, (int)(await PostAsync(host, "/v1/traces", Session(), "Content-Type", Protobuf)).StatusCode);

        Assert.Equal(before, ReceivedTraffic.Exchanges(host));
    }

    // E2.1: Foundry reads OTLP in protobuf or JSON, plain or gzip, on POST /v1/traces
    [Fact]
    public async Task Another_media_type_encoding_or_path_is_refused_without_a_500()
    {
        var session = Session();

        Assert.Equal(415, (int)(await PostAsync(host, "/v1/traces", session, "Content-Type", "text/plain", "x-foundry-token", PaymentsToken)).StatusCode);
        Assert.Equal(415, (int)(await PostAsync(host, "/v1/traces", session, "Content-Type", Protobuf, "Content-Encoding", "br", "x-foundry-token", PaymentsToken)).StatusCode);
        Assert.Equal(404, (int)(await PostAsync(host, "/v1/metrics", session, "Content-Type", Protobuf, "x-foundry-token", PaymentsToken)).StatusCode);
    }

    // Untrusted input: a payload that is not an OTLP export, or a gzip that is not one, is refused 400
    [Fact]
    public async Task A_payload_that_is_not_an_otlp_export_is_refused_400()
    {
        Assert.Equal(400, (int)(await ExportAsync(host, PaymentsToken, Encoding.UTF8.GetBytes("not a protobuf export"))).StatusCode);
        Assert.Equal(400, (int)(await PostAsync(host, "/v1/traces", Session(), "Content-Type", Protobuf, "Content-Encoding", "gzip", "x-foundry-token", PaymentsToken)).StatusCode);
    }

    // Untrusted input: over 4 MiB declared, or a valid export whose gzip inflates past 32 times its size (at least 1 MiB,
    // at most 8 MiB), is refused 413 before it is read whole
    [Fact]
    public async Task An_export_too_large_or_a_gzip_bomb_is_refused_413()
    {
        Assert.Equal("HTTP/1.1 413 Request Entity Too Large", DeclaredLengthAnswer(Port, PaymentsToken, 5L * 1024 * 1024));

        var bomb = Gzip(Export([new ServerCall("GET", "/pastry/Baba", 200, new string('a', 9 * 1024 * 1024))], 0));
        Assert.True(bomb.Length < 64 * 1024);
        Assert.Equal(413, (int)(await PostAsync(host, "/v1/traces", bomb, "Content-Type", Protobuf, "Content-Encoding", "gzip", "x-foundry-token", PaymentsToken)).StatusCode);
    }

    // Untrusted input: the token is checked before a byte of the body is read, and an export must declare its length
    [Fact]
    public void An_unknown_token_is_refused_before_the_body_and_an_export_without_length_is_411()
    {
        Assert.Equal("HTTP/1.1 401 Unauthorized", DeclaredLengthAnswer(Port, "fdy_unknown0000000000", 1_000_000));

        Assert.Equal("HTTP/1.1 411 Length Required", ChunkedAnswer(Port, PaymentsToken));
    }

    // M1, E2.1: exports that stall hold the in-flight budget only until the read timeout (2 s in tests): answered 408, their
    // connections closed, their slots freed; one team space holds at most half the budget, over HTTP and gRPC (UNAVAILABLE
    // with a RetryInfo of 1 s, its export never read), another team's Collector still gets in
    [Fact]
    public async Task Stalled_exports_hold_the_budget_only_until_the_read_timeout_and_only_half_of_it()
    {
        List<Socket> stalled = [];
        try
        {
            for (var index = 0; index < 2; index++)
            {
                stalled.Add(Stall(Port, PaymentsToken, 4L * 1024 * 1024));
            }

            await AwaitExportingAsync(2);

            var received = ReceivedTraffic.Exchanges(host);
            var busy = await ExportAsync(host, PaymentsToken, Session());
            Assert.Equal(429, (int)busy.StatusCode);
            Assert.Equal(("1", true), (RetryAfter(busy), busy.Headers.ConnectionClose));
            Assert.NotEmpty(await busy.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            var grpcBusy = await GrpcExports.ExportAsync(host.Receiver.GrpcPort, PaymentsToken, GrpcExports.Framed(Session()));
            Assert.Equal(GrpcExports.Unavailable, grpcBusy.GrpcStatus);
            Assert.NotEmpty(grpcBusy.Message);
            // RetryInfo { retry_delay: Duration { seconds: 1 } }
            Assert.True(GrpcExports.Contains(grpcBusy.Details!, [0x0A, 0x02, 0x08, 0x01]), Convert.ToHexString(grpcBusy.Details!));
            await KeptAsync(host);
            Assert.Equal(received, ReceivedTraffic.Exchanges(host));
            Assert.Equal(200, (int)(await ExportAsync(host, ClaimsToken, Session())).StatusCode);

            foreach (var socket in stalled)
            {
                var answer = Answered(socket);
                Assert.StartsWith("HTTP/1.1 408 Request Timeout", answer, StringComparison.Ordinal);
                Assert.Contains("Connection: close", answer, StringComparison.OrdinalIgnoreCase);
                Assert.False(answer.EndsWith("\r\n\r\n", StringComparison.Ordinal), answer);
            }

            await AwaitExportingAsync(0);
            Assert.Equal(200, (int)(await ExportAsync(host, PaymentsToken, Session())).StatusCode);
        }
        finally
        {
            stalled.ForEach(socket => socket.Dispose());
        }
    }

    // M2, E2.1: connections that send no request (24 at most in tests) are closed after the read timeout: they never lock
    // the Collectors out; the cap per remote address is ConnectionCountTest's
    [Fact]
    public async Task Idle_connections_are_closed_after_the_read_timeout_and_never_lock_the_collectors_out()
    {
        await AwaitConnectionsAsync(0);
        List<Socket> idle = [];
        // the read timeout (2 s in tests) closes them, before Kestrel's idle timeout (4 s) would: counted by the receiver,
        // not measured on the clock of a shared runner
        var expiredBefore = host.Receiver.ExpiredConnections();
        try
        {
            for (var index = 0; index < 24; index++)
            {
                idle.Add(Idle(Port));
            }

            await AwaitConnectionsAsync(24);
            // the 25th is refused as soon as accepted (never counted among the expired below), however slow the runner
            using (var beyondAll = Idle(Port))
            {
                Assert.True(ClosedWithin(beyondAll, 10_000));
            }

            foreach (var socket in idle)
            {
                Assert.True(ClosedWithin(socket, 10_000));
            }

            await AwaitConnectionsAsync(0);
            Assert.Equal(expiredBefore + idle.Count, host.Receiver.ExpiredConnections());
            Assert.Equal(200, (int)(await ExportAsync(host, PaymentsToken, Session())).StatusCode);
        }
        finally
        {
            idle.ForEach(socket => socket.Dispose());
        }
    }

    private async Task AwaitConnectionsAsync(int expected)
    {
        var deadline = DateTimeOffset.UtcNow.AddSeconds(5);
        while (host.Receiver.Connections() != expected && DateTimeOffset.UtcNow < deadline)
        {
            await Task.Delay(50, TestContext.Current.CancellationToken);
        }

        Assert.Equal(expected, host.Receiver.Connections());
    }

    private async Task AwaitExportingAsync(int expected)
    {
        var deadline = DateTimeOffset.UtcNow.AddSeconds(5);
        while (host.Receiver.Exporting() != expected && DateTimeOffset.UtcNow < deadline)
        {
            await Task.Delay(50, TestContext.Current.CancellationToken);
        }

        Assert.Equal(expected, host.Receiver.Exporting());
    }
}
