using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using Google.Protobuf;
using OpenTelemetry.Proto.Collector.Trace.V1;
using OpenTelemetry.Proto.Common.V1;
using OpenTelemetry.Proto.Resource.V1;
using OpenTelemetry.Proto.Trace.V1;

namespace Foundry.IntegrationTest.Traffic;

/// <summary>
/// What a Collector sends Foundry's OTLP receiver in the integration tests (E2.1, E2.7): the recorded pastry session of
/// <c>pastry-session.otlp.json</c> (12 HTTP server spans of API Pastry, one of them without its response body, and 30
/// database spans), encoded in protobuf, posted with a team token.
/// </summary>
internal static class OtlpExports
{
    public const string PaymentsToken = "fdy_5b0e9c71d4a2e83f2a";
    public const string ClaimsToken = "fdy_c1a1m5c1a1m5c1a1m5";
    public const string PausedToken = "fdy_pau5edpau5edpau5ed";
    public const string Protobuf = "application/x-protobuf";
    public const string Json = "application/json";

    /// <summary>The loopback address the receiver listens on (it binds 0.0.0.0): <c>localhost</c> could try ::1 first.</summary>
    public const string Loopback = "127.0.0.1";

    /// <summary>
    /// The client of the exports. The receiver closes a kept-alive connection that brings no request within the read
    /// timeout (2 s in tests, M2: <c>OtlpConnections</c>); a request written on it as it closes is reset, and a POST is
    /// never retried (SocketsHttpHandler does not retry one), the asynchronous close RFC 9112 §9.5 leaves to the client.
    /// So the client never reuses a connection idle for half the read timeout: a test that waits for the read timeout
    /// (stalled exports answered 408) then exports opens a new one.
    /// </summary>
    private static readonly HttpClient Client = new(new SocketsHttpHandler
    {
        ConnectTimeout = TimeSpan.FromSeconds(10),
        PooledConnectionIdleTimeout = TimeSpan.FromSeconds(1),
    })
    {
        Timeout = TimeSpan.FromSeconds(30),
    };

    /// <summary>The recorded session as the JSON encoding of OTLP.</summary>
    public static string SessionJson() =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Simulations", "reference", "pastry-session.otlp.json"));

    /// <summary>The recorded session in the protobuf encoding of OTLP, parsed from its JSON encoding.</summary>
    public static byte[] Session() => JsonParser.Default.Parse<ExportTraceServiceRequest>(SessionJson()).ToByteArray();

    /// <summary>One HTTP server span, its response body omitted when blank.</summary>
    public sealed record ServerCall(string Method, string Path, int Status, string ResponseBody);

    /// <summary>An export of these HTTP server calls and of that many database query spans.</summary>
    public static byte[] Export(IEnumerable<ServerCall> calls, int databaseQueries)
    {
        var scope = new ScopeSpans();
        foreach (var call in calls)
        {
            var span = new Span { Name = call.Method + " " + call.Path, Kind = Span.Types.SpanKind.Server };
            span.Attributes.AddRange(Attributes(call));
            scope.Spans.Add(span);
        }

        for (var index = 0; index < databaseQueries; index++)
        {
            var query = new Span { Name = "SELECT orders", Kind = Span.Types.SpanKind.Client };
            query.Attributes.Add(Text("db.system.name", "postgresql"));
            scope.Spans.Add(query);
        }

        var resource = new Resource();
        resource.Attributes.Add(Text("service.name", "orders-svc"));
        var resourceSpans = new ResourceSpans { Resource = resource };
        resourceSpans.ScopeSpans.Add(scope);
        var request = new ExportTraceServiceRequest();
        request.ResourceSpans.Add(resourceSpans);
        return request.ToByteArray();
    }

    /// <summary>The export in the JSON encoding of OTLP: lowerCamelCase, kinds as numbers.</summary>
    public static byte[] JsonOf(byte[] protobuf) =>
        Encoding.UTF8.GetBytes(new JsonFormatter(JsonFormatter.Settings.Default.WithFormatEnumsAsIntegers(true))
            .Format(ExportTraceServiceRequest.Parser.ParseFrom(protobuf)));

    public static byte[] Gzip(byte[] content)
    {
        using var compressed = new MemoryStream();
        using (var gzip = new GZipStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            gzip.Write(content);
        }

        return compressed.ToArray();
    }

    /// <summary>Posts an export with the protobuf content type and this token.</summary>
    public static Task<HttpResponseMessage> ExportAsync(OtlpHost host, string token, byte[] body) =>
        PostAsync(host, "/v1/traces", body, "Content-Type", Protobuf, "x-foundry-token", token);

    /// <summary>Posts a body to the HTTP receiver, with these header names and values.</summary>
    public static Task<HttpResponseMessage> PostAsync(OtlpHost host, string path, byte[] body, params string[] headers) =>
        PostAsync(host, host.Receiver.Port, path, body, headers);

    /// <summary>Posts a body in HTTP/1.1 to that port of the receiver; once accepted, waits until it is kept.</summary>
    public static async Task<HttpResponseMessage> PostAsync(OtlpHost host, int port, string path, byte[] body, params string[] headers)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"http://{Loopback}:{port}{path}")
        {
            Version = HttpVersion.Version11,
            VersionPolicy = HttpVersionPolicy.RequestVersionExact,
            Content = new ByteArrayContent(body),
        };
        for (var index = 0; index + 1 < headers.Length; index += 2)
        {
            if (!request.Headers.TryAddWithoutValidation(headers[index], headers[index + 1]))
            {
                request.Content.Headers.TryAddWithoutValidation(headers[index], headers[index + 1]);
            }
        }

        var answer = await Client.SendAsync(request, TestContext.Current.CancellationToken);
        await answer.Content.LoadIntoBufferAsync(TestContext.Current.CancellationToken);
        if (answer.StatusCode == HttpStatusCode.OK)
        {
            await KeptAsync(host);
        }

        return answer;
    }

    /// <summary>
    /// Waits until the exports answered are kept: the receiver answers once an export is queued and keeps it right after,
    /// freeing its slot then; at most 5 s, the time stalled exports of other tests hold theirs.
    /// </summary>
    public static async Task KeptAsync(OtlpHost host)
    {
        var deadline = DateTimeOffset.UtcNow.AddSeconds(5);
        while (host.Receiver.Exporting() > 0 && DateTimeOffset.UtcNow < deadline)
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }
    }

    public static string? RetryAfter(HttpResponseMessage answer) =>
        answer.Headers.TryGetValues("Retry-After", out var values) ? values.First() : null;

    public static string? ContentType(HttpResponseMessage answer) => answer.Content.Headers.ContentType?.ToString();

    /// <summary>
    /// The status line the receiver answers to a request that only declares its length, with this token, before any byte of
    /// its body is sent: what a client exporting too much at once, or without a token, meets.
    /// </summary>
    public static string DeclaredLengthAnswer(int port, string token, long length)
    {
        using var socket = Stall(port, token, length);
        return StatusLine(socket);
    }

    /// <summary>
    /// The status line answered to a request that declares no length (chunked) and sends only its head, so that an early
    /// answer cannot race a body still being written.
    /// </summary>
    public static string ChunkedAnswer(int port, string token)
    {
        using var socket = Connected(port);
        socket.ReceiveTimeout = 10_000;
        socket.Send(Encoding.ASCII.GetBytes("POST /v1/traces HTTP/1.1\r\nHost: localhost\r\nContent-Type: " + Protobuf
            + "\r\nx-foundry-token: " + token + "\r\nTransfer-Encoding: chunked\r\n\r\n"));
        return StatusLine(socket);
    }

    /// <summary>
    /// The whole answer to a request that declares no length at all, neither <c>Content-Length</c> nor chunked: its head
    /// alone, as an HTTP/1.1 POST without a body may be sent.
    /// </summary>
    public static string LengthlessAnswer(int port, string token)
    {
        using var socket = Connected(port);
        socket.ReceiveTimeout = 10_000;
        socket.Send(Encoding.ASCII.GetBytes("POST /v1/traces HTTP/1.1\r\nHost: localhost\r\nContent-Type: " + Protobuf
            + "\r\nx-foundry-token: " + token + "\r\n\r\n"));
        return Answered(socket);
    }

    /// <summary>
    /// The whole answer to a request that declares its length, with this token, before any byte of its body is sent: its
    /// head and text, up to the close of the connection.
    /// </summary>
    public static string DeclaredLengthWholeAnswer(int port, string token, long length)
    {
        using var socket = Stall(port, token, length);
        return Answered(socket);
    }

    /// <summary>A request that declares its length, sends ten bytes of it and stalls.</summary>
    public static Socket Stall(int port, string token, long length) => Stall(port, token, length, string.Empty);

    /// <summary>A request that declares its length and that content encoding (none when empty), sends ten bytes of it and stalls.</summary>
    public static Socket Stall(int port, string token, long length, string contentEncoding)
    {
        var socket = Connected(port);
        socket.ReceiveTimeout = 10_000;
        var encoding = contentEncoding.Length == 0 ? string.Empty : "\r\nContent-Encoding: " + contentEncoding;
        socket.Send(Encoding.ASCII.GetBytes("POST /v1/traces HTTP/1.1\r\nHost: localhost\r\nContent-Type: " + Protobuf
            + encoding + "\r\nx-foundry-token: " + token + "\r\nContent-Length: " + length + "\r\n\r\n"));
        socket.Send(new byte[10]);
        return socket;
    }

    /// <summary>A kept-alive connection that sends a whole export with this token and reads the head of its answer.</summary>
    public static Socket Exported(int port, string token, byte[] export, out string head)
    {
        var socket = Connected(port);
        socket.ReceiveTimeout = 10_000;
        socket.Send([.. Encoding.ASCII.GetBytes("POST /v1/traces HTTP/1.1\r\nHost: localhost\r\nContent-Type: " + Protobuf
            + "\r\nx-foundry-token: " + token + "\r\nContent-Length: " + export.Length + "\r\n\r\n"), .. export]);
        head = Head(socket);
        return socket;
    }

    /// <summary>A connection that sends nothing.</summary>
    public static Socket Idle(int port) => Connected(port);

    /// <summary>
    /// Whether the receiver closes that connection within this delay. Waits with <see cref="Socket.Poll(int, SelectMode)"/>
    /// rather than <c>ReceiveTimeout</c>: macOS refuses <c>SO_RCVTIMEO</c> (EINVAL) on a socket the peer already closed,
    /// where Linux accepts it. What the receiver may write before it closes is read and left out: only the end of the
    /// connection counts.
    /// </summary>
    public static bool ClosedWithin(Socket socket, int milliseconds)
    {
        try
        {
            var clock = Stopwatch.StartNew();
            var received = new byte[1024];
            while (clock.ElapsedMilliseconds < milliseconds)
            {
                var left = Math.Max(1, milliseconds - clock.ElapsedMilliseconds);
                var microseconds = (int)Math.Min(int.MaxValue, left * 1000L);
                if (socket.Poll(microseconds, SelectMode.SelectRead) && socket.Receive(received) == 0)
                {
                    return true;
                }
            }

            return false;
        }
        catch (SocketException)
        {
            return true;
        }
    }

    /// <summary>The status line and headers the receiver answered on that connection, up to the blank line.</summary>
    public static string Head(Socket socket)
    {
        var head = new StringBuilder();
        var one = new byte[1];
        while (!EndsWithBlankLine(head) && socket.Receive(one) == 1)
        {
            head.Append((char)one[0]);
        }

        return head.ToString();
    }

    /// <summary>
    /// The head the receiver answered on that connection, then the first chunk of its body (an answer of unknown length is
    /// chunked), or the body its <c>Content-Length</c> declares.
    /// </summary>
    public static string Answered(Socket socket)
    {
        var head = Head(socket);
        var lines = head.Split("\r\n");
        var declared = lines.FirstOrDefault(line => line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase));
        var length = declared is null
            ? int.Parse(Line(socket), System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture)
            : int.Parse(declared["Content-Length:".Length..], System.Globalization.CultureInfo.InvariantCulture);
        var body = new byte[length];
        var received = 0;
        while (received < body.Length)
        {
            received += socket.Receive(body, received, body.Length - received, SocketFlags.None);
        }

        return head + Encoding.UTF8.GetString(body);
    }

    /// <summary>The status line the receiver answered on that connection.</summary>
    public static string StatusLine(Socket socket) => Line(socket);

    /// <summary>The next line the receiver answered on that connection, its end read and dropped.</summary>
    private static string Line(Socket socket)
    {
        var line = new StringBuilder();
        var one = new byte[1];
        while (socket.Receive(one) == 1 && one[0] != '\r')
        {
            line.Append((char)one[0]);
        }

        socket.Receive(one);
        return line.ToString();
    }

    private static bool EndsWithBlankLine(StringBuilder head) =>
        head.Length >= 4 && head[^4] == '\r' && head[^3] == '\n' && head[^2] == '\r' && head[^1] == '\n';

    private static Socket Connected(int port)
    {
        var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        socket.Connect(IPAddress.Loopback, port);
        return socket;
    }

    private static List<KeyValue> Attributes(ServerCall call)
    {
        List<KeyValue> attributes =
        [
            Text("http.request.method", call.Method),
            Text("url.path", call.Path),
            new KeyValue { Key = "http.response.status_code", Value = new AnyValue { IntValue = call.Status } },
            Text("http.request.header.authorization", "Bearer secret-of-ines"),
            Text("http.response.header.content-type", "application/json"),
        ];
        if (!string.IsNullOrWhiteSpace(call.ResponseBody))
        {
            attributes.Add(Text("http.response.body.content", call.ResponseBody));
        }

        return attributes;
    }

    private static KeyValue Text(string key, string value) => new() { Key = key, Value = new AnyValue { StringValue = value } };
}
