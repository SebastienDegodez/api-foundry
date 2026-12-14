using System.Text;
using static Foundry.IntegrationTest.Traffic.OtlpExports;

namespace Foundry.IntegrationTest.Traffic;

/// <summary>
/// What the OTLP receiver answers a Collector (E2.1, §11 Innocuité): over HTTP, a refusal tells why in plain text, with a
/// retry delay only when the Collector retries, and closes the connection when it is sent before the body was read whole,
/// so that the rest of it is never read; an accepted export its empty response in the encoding of the request. Over gRPC,
/// a refusal tells its status and why, a <c>RetryInfo</c> only when the Collector retries. The receiver never names its
/// server. What a refusal says is not asserted, only that it says something.
/// </summary>
[Collection(OtlpReceiverTests.Name)]
public sealed class OtlpAnswersApiTest(OtlpHost host)
{
    private const string UnknownToken = "fdy_unknown0000000000";
    private const string MetricsExport = "/opentelemetry.proto.collector.metrics.v1.MetricsService/Export";

    private int Port => host.Receiver.Port;

    // E2.1, E2.7: 401, 404, 415 (another media type, or none), 400
    [Fact]
    public async Task Each_refusal_tells_the_collector_why_in_plain_text_without_a_retry_delay()
    {
        var session = Session();

        List<HttpResponseMessage> refusals =
        [
            await ExportAsync(host, UnknownToken, session),
            await ExportAsync(host, "not-a-token", session),
            await PostAsync(host, "/v1/metrics", session, "Content-Type", Protobuf, "x-foundry-token", PaymentsToken),
            await PostAsync(host, "/v1/traces", session, "Content-Type", "text/plain", "x-foundry-token", PaymentsToken),
            await PostAsync(host, "/v1/traces", session, "x-foundry-token", PaymentsToken),
            await ExportAsync(host, PaymentsToken, Encoding.UTF8.GetBytes("not a protobuf export")),
        ];

        Assert.Equal([401, 401, 404, 415, 415, 400], refusals.Select(refused => (int)refused.StatusCode));
        foreach (var refused in refusals)
        {
            Assert.Equal(("text/plain; charset=utf-8", null, false), (ContentType(refused), RetryAfter(refused), refused.Headers.Contains("Server")));
            Assert.NotEmpty(await refused.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        }
    }

    // Untrusted input: an export of no declared length (411), or declared over 4 MiB (413), is answered before a byte of it
    // is read, its text then the connection closed
    [Fact]
    public void An_export_refused_before_its_body_is_read_is_told_why_and_its_connection_closed()
    {
        foreach (var answer in new[] { LengthlessAnswer(Port, PaymentsToken), DeclaredLengthWholeAnswer(Port, PaymentsToken, 5L * 1024 * 1024) })
        {
            var (head, text) = Split(answer);
            Assert.Contains("Connection: close", head, StringComparison.OrdinalIgnoreCase);
            Assert.NotEmpty(text);
        }

        Assert.StartsWith("HTTP/1.1 411 Length Required", LengthlessAnswer(Port, PaymentsToken), StringComparison.Ordinal);
    }

    // §11 Innocuité: a refusal sent before the body was read closes the connection, one sent once it was read keeps it
    [Fact]
    public async Task A_refusal_closes_the_connection_only_when_the_export_was_not_read_whole()
    {
        var unread = await ExportAsync(host, UnknownToken, Session());
        var read = await ExportAsync(host, PaymentsToken, Encoding.UTF8.GetBytes("not a protobuf export"));

        Assert.Equal((401, true), ((int)unread.StatusCode, unread.Headers.ConnectionClose));
        Assert.Equal((400, false), ((int)read.StatusCode, read.Headers.ConnectionClose ?? false));
    }

    // E2.1: an accepted protobuf export is answered an empty ExportTraceServiceResponse in protobuf
    [Fact]
    public async Task An_accepted_protobuf_export_is_answered_an_empty_protobuf_response()
    {
        var accepted = await ExportAsync(host, PaymentsToken, Session());

        Assert.Equal((200, Protobuf, 0L), ((int)accepted.StatusCode, ContentType(accepted), accepted.Content.Headers.ContentLength));
        Assert.False(accepted.Headers.Contains("Server"));
    }

    // E2.1, E2.7: each gRPC refusal its status and a message, never a RetryInfo when the Collector must not retry
    [Fact]
    public async Task Each_grpc_refusal_tells_the_collector_why_and_carries_no_retry_delay_unless_retried()
    {
        var session = Session();

        List<GrpcExports.Answer> refusals =
        [
            await GrpcAsync(UnknownToken, GrpcExports.Framed(session)),
            await GrpcExports.CallAsync(host.Receiver.GrpcPort, MetricsExport, PaymentsToken, new ByteArrayContent(GrpcExports.Framed(session))),
            await GrpcAsync(PaymentsToken, GrpcExports.Framed(true, session.Length, session)),
            await GrpcAsync(PaymentsToken, GrpcExports.Framed(Encoding.UTF8.GetBytes("not a protobuf export"))),
            await GrpcAsync(PaymentsToken, [.. GrpcExports.Framed(session), .. GrpcExports.Framed(session)]),
        ];

        Assert.Equal(
            [GrpcExports.Unauthenticated, GrpcExports.Unimplemented, GrpcExports.InvalidArgument, GrpcExports.InvalidArgument, GrpcExports.InvalidArgument],
            refusals.Select(refused => refused.GrpcStatus));
        foreach (var refused in refusals)
        {
            Assert.Equal((200, "application/grpc", null), (refused.HttpStatus, refused.ContentType, refused.Details));
            Assert.NotEmpty(refused.Message);
        }
    }

    // E2.1: a Collector may name the identity compression, and the protobuf subtype of gRPC
    [Fact]
    public async Task A_grpc_export_named_identity_or_grpc_proto_is_received()
    {
        var before = ReceivedTraffic.Exchanges(host);
        var proto = new ByteArrayContent(GrpcExports.Framed(Session()));
        proto.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/grpc+proto");

        var identity = await GrpcAsync(PaymentsToken, GrpcExports.Framed(Session()), "grpc-encoding", "identity");
        var grpcProto = await GrpcExports.CallAsync(host.Receiver.GrpcPort, GrpcExports.Export, PaymentsToken, proto);
        await KeptAsync(host);

        Assert.Equal((GrpcExports.Ok, GrpcExports.Ok), (identity.GrpcStatus, grpcProto.GrpcStatus));
        Assert.Equal(before + 24, ReceivedTraffic.Exchanges(host));
    }

    // Untrusted gRPC input: a call that ends before the length its prefix declares is refused, even when what is missing
    // would read as the end of an export
    [Fact]
    public async Task A_grpc_message_shorter_than_its_prefix_declares_is_refused()
    {
        var session = Session();
        // An unknown field (99, length-delimited) declared 10 bytes long, which the call never sends.
        byte[] cut = [.. session, 0x9A, 0x06, 0x0A];

        var answer = await GrpcAsync(PaymentsToken, GrpcExports.Framed(false, cut.Length + 10, cut));

        Assert.Equal(GrpcExports.InvalidArgument, answer.GrpcStatus);
    }

    private Task<GrpcExports.Answer> GrpcAsync(string? token, byte[] body, params string[] headers) =>
        GrpcExports.ExportAsync(host.Receiver.GrpcPort, token, body, headers);

    private static (string Head, string Text) Split(string answer)
    {
        var blank = answer.IndexOf("\r\n\r\n", StringComparison.Ordinal);
        return (answer[..blank], answer[(blank + 4)..]);
    }
}
