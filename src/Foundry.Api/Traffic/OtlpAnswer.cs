using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Http.Features;

namespace Foundry.Api.Traffic;

/// <summary>
/// An answer of the OTLP receiver: its HTTP status, a short text for the Collector's log, and, for a refusal the
/// Collector retries, how many seconds it waits first. Over HTTP, an accepted export answers an empty
/// <c>ExportTraceServiceResponse</c> in the encoding of the request (protobuf, or <c>{}</c> in JSON), a refusal its text
/// and its <c>Retry-After</c>; over gRPC, the status of its code, a refusal the Collector retries carrying a
/// <c>google.rpc.RetryInfo</c> of its delay, as OTLP asks. An answer sent before the request was read whole closes the
/// HTTP/1.1 connection, so that the rest of it is never read.
/// </summary>
internal sealed record OtlpAnswer(int Status, string Text, long RetryAfterSeconds)
{
    private const long NoRetry = 0;
    private const string RetryInfo = "type.googleapis.com/google.rpc.RetryInfo";
    private const int GrpcUnavailable = 14;

    /// <summary>The gRPC status code of each HTTP status the receiver answers.</summary>
    private static readonly Dictionary<int, int> GrpcCodes = new()
    {
        [200] = 0,
        [400] = 3,
        [401] = 16,
        [404] = 12,
        [408] = 4,
        [411] = 3,
        [413] = 8,
        [415] = 12,
        [429] = 14,
        [503] = 14,
    };

    /// <summary>
    /// The reason phrase of a 413 as Netty words it (RFC 2616), where Kestrel writes <c>Payload Too Large</c>; Kestrel's
    /// standard phrase for every other status.
    /// </summary>
    private const string TooLargePhrase = "Request Entity Too Large";

    // Stryker disable once String : an accepted export is answered without its text, over HTTP and gRPC alike
    public static OtlpAnswer Accepted() => new(200, string.Empty, NoRetry);

    public static OtlpAnswer BadRequest(string reason) => new(400, reason, NoRetry);

    public static OtlpAnswer Unauthorized() => new(401, "The x-foundry-token header names no team space", NoRetry);

    public static OtlpAnswer NotFound() =>
        new(404, "Foundry receives OTLP traces on POST /v1/traces and on the gRPC TraceService/Export", NoRetry);

    public static OtlpAnswer Timeout() => new(408, "The export did not arrive in time", NoRetry);

    public static OtlpAnswer LengthRequired() => new(411, "Foundry reads an export whose Content-Length is declared", NoRetry);

    public static OtlpAnswer TooLarge() => new(413, "The export is larger than Foundry reads", NoRetry);

    public static OtlpAnswer Unsupported() => new(415, "Foundry reads OTLP in protobuf or JSON, plain or gzip", NoRetry);

    public static OtlpAnswer Busy() => Busy(1);

    /// <summary>Too many exports at once, or a full queue: retry after that many seconds.</summary>
    public static OtlpAnswer Busy(long retryAfterSeconds) =>
        new(429, "Foundry receives too many exports at once: retry", retryAfterSeconds);

    /// <summary>The team space switched its reception off (E2.5).</summary>
    public static OtlpAnswer SwitchedOff(long retryAfterSeconds) =>
        new(503, "The reception of this team space is switched off", retryAfterSeconds);

    public static OtlpAnswer Unavailable() => new(503, "Foundry could not keep the export: retry", 1);

    public int GrpcCode() => GrpcCodes.GetValueOrDefault(Status, GrpcUnavailable);

    /// <summary>
    /// Sends the answer to an OTLP/HTTP request; <paramref name="unread"/> when its body was not read whole, the
    /// connection then closed once answered.
    /// </summary>
    public async Task SendAsync(HttpContext context, bool unread)
    {
        var response = context.Response;
        if (response.HasStarted || context.RequestAborted.IsCancellationRequested)
        {
            return;
        }

        response.StatusCode = Status;
        context.Features.Get<IHttpResponseFeature>()!.ReasonPhrase = Status == 413 ? TooLargePhrase : null;
        if (RetryAfterSeconds > NoRetry)
        {
            response.Headers.RetryAfter = RetryAfterSeconds.ToString(CultureInfo.InvariantCulture);
        }

        if (Status == 200)
        {
            await SendAcceptedAsync(context);
            return;
        }

        response.ContentType = "text/plain; charset=utf-8";
        if (unread)
        {
            response.Headers.Connection = "close";
        }

        await response.WriteAsync(Text, context.RequestAborted);
    }

    /// <summary>
    /// Sends the answer to a gRPC call: an accepted export its empty response message and the status <c>OK</c> in its
    /// trailers; a refusal its status in the headers alone (Trailers-Only), its text percent-encoded, and its
    /// <c>RetryInfo</c> when the Collector retries.
    /// </summary>
    public async Task SendGrpcAsync(HttpContext context)
    {
        var response = context.Response;
        if (response.HasStarted || context.RequestAborted.IsCancellationRequested)
        {
            return;
        }

        response.StatusCode = 200;
        response.ContentType = "application/grpc";
        var code = GrpcCode();
        if (code == 0)
        {
            response.AppendTrailer("grpc-status", "0");
            await response.Body.WriteAsync(new byte[5], context.RequestAborted);
            return;
        }

        response.Headers["grpc-status"] = code.ToString(CultureInfo.InvariantCulture);
        response.Headers["grpc-message"] = PercentEncoded(Text);
        if (RetryAfterSeconds > NoRetry)
        {
            response.Headers["grpc-status-details-bin"] = Convert.ToBase64String(RetryStatus(code)).TrimEnd('=');
        }

        // Stryker disable once Statement : the handler's return completes the Trailers-Only answer the same way
        await response.CompleteAsync();
    }

    private static async Task SendAcceptedAsync(HttpContext context)
    {
        if (OtlpRequest.Json(context.Request))
        {
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync("{}", context.RequestAborted);
            return;
        }

        context.Response.ContentType = "application/x-protobuf";
        context.Response.ContentLength = 0;
    }

    /// <summary>
    /// A <c>google.rpc.Status</c> of this code and text whose details hold one <c>google.rpc.RetryInfo</c> of the delay,
    /// in protobuf.
    /// </summary>
    private byte[] RetryStatus(int code)
    {
        var duration = new Protobuf().Varint(1, RetryAfterSeconds).Bytes();
        var retryInfo = new Protobuf().Field(1, duration).Bytes();
        var any = new Protobuf().Field(1, Encoding.UTF8.GetBytes(RetryInfo)).Field(2, retryInfo).Bytes();
        return new Protobuf().Varint(1, code).Field(2, Encoding.UTF8.GetBytes(Text)).Field(3, any).Bytes();
    }

    /// <summary>The text as gRPC writes a <c>grpc-message</c>: percent-encoded UTF-8.</summary>
    public static string PercentEncoded(string text)
    {
        var encoded = new StringBuilder();
        foreach (var unit in Encoding.UTF8.GetBytes(text))
        {
            var plain = unit is >= 0x20 and <= 0x7e && unit != '%';
            encoded.Append(plain ? ((char)unit).ToString() : "%" + unit.ToString("X2", CultureInfo.InvariantCulture));
        }

        return encoded.ToString();
    }

    /// <summary>Writes a protobuf message of varint and length-delimited fields.</summary>
    private sealed class Protobuf
    {
        private readonly List<byte> written = [];

        public Protobuf Varint(int field, long value)
        {
            Raw(field << 3);
            Raw(value);
            return this;
        }

        public Protobuf Field(int field, byte[] value)
        {
            Raw((field << 3) | 2);
            Raw(value.Length);
            written.AddRange(value);
            return this;
        }

        public byte[] Bytes() => written.ToArray();

        /// <summary>A varint: seven bits a byte, the lowest first, each byte but the last flagged 0x80.</summary>
        private void Raw(long value)
        {
            var rest = (ulong)value;
            while ((rest & ~0x7FUL) != 0)
            {
                written.Add((byte)((rest & 0x7F) | 0x80));
                rest /= 128;
            }

            written.Add((byte)rest);
        }
    }
}
