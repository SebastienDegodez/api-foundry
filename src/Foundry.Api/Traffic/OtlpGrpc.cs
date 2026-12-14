using System.Buffers.Binary;
using Foundry.Application.Traffic;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Traffic;

/// <summary>
/// Reads an OTLP gRPC call within its bounds (E2.1, §11 Innocuité), as a Collector's <c>otlp</c> exporter makes it:
/// HTTP/2, <c>POST /opentelemetry.proto.collector.trace.v1.TraceService/Export</c>, <c>application/grpc</c>, one message
/// prefixed by its compressed flag and its length (5 bytes), plain or gzip (<c>grpc-encoding</c>). What refuses it before
/// a byte of its message is read: its version, path and method, media type, compression and token; then the length of its
/// one message, within <c>max-request-size</c>, read from its prefix before the message is.
/// </summary>
internal static class OtlpGrpc
{
    public const string Export = "/opentelemetry.proto.collector.trace.v1.TraceService/Export";
    private const int PrefixLength = 5;
    private const string Gzip = "gzip";
    private const string Identity = "identity";

    /// <summary>
    /// The prefix of the one message of a call: compressed or not, its length, the bytes read past it, and when the read
    /// timeout of the whole call ends.
    /// </summary>
    public sealed record Frame(bool Compressed, long Length, DateTimeOffset Deadline);

    /// <summary>Whether the request is HTTP/2, as every gRPC call is: else answered in HTTP.</summary>
    public static bool Http2(HttpRequest request) => HttpProtocol.IsHttp2(request.Protocol);

    /// <summary>
    /// Why the call is refused before its message is read, if it is; otherwise the team space its token designates, none
    /// for a token not issued, which the receiver answers <c>UNAUTHENTICATED</c>.
    /// </summary>
    public static OtlpAnswer? Refusal(HttpRequest request, ITrafficTokensGateway tokens, out TeamSpaceId? teamSpace)
    {
        teamSpace = null;
        if (!string.Equals(Export, request.Path.Value, StringComparison.Ordinal) || !HttpMethods.IsPost(request.Method))
        {
            return OtlpAnswer.NotFound();
        }

        if (!IsGrpc(OtlpRequest.Header(request, "content-type")) || !KnownCompression(request))
        {
            return OtlpAnswer.Unsupported();
        }

        teamSpace = OtlpRequest.TeamSpace(request, tokens);
        return null;
    }

    /// <summary>Why the call is refused once its prefix is read, if it is.</summary>
    public static OtlpAnswer? Refusal(HttpRequest request, Frame frame, OtlpLimits limits)
    {
        if (frame.Length > limits.MaxRequestSize)
        {
            return OtlpAnswer.TooLarge();
        }

        return frame.Compressed && !IsGzip(request) ? OtlpAnswer.BadRequest("A compressed message without grpc-encoding gzip") : null;
    }

    /// <summary>The bytes the message holds once read and inflated, reserved before.</summary>
    public static long Reservation(Frame frame, OtlpLimits limits) =>
        frame.Length + (frame.Compressed ? OtlpRequest.InflationLimit(frame.Length, limits) : 0);

    public static long InflationLimit(Frame frame, OtlpLimits limits) => OtlpRequest.InflationLimit(frame.Length, limits);

    /// <summary>
    /// The prefix of the call's message; fails with <see cref="NotOneMessageException"/> when the call ends before it, with
    /// <see cref="ReadTimeoutException"/> when it does not arrive in time.
    /// </summary>
    public static async Task<Frame> PrefixAsync(HttpContext context, OtlpLimits limits, TimeProvider clock)
    {
        var deadline = clock.GetUtcNow() + limits.ReadTimeout;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);
        timeout.CancelAfter(limits.ReadTimeout);
        var head = new byte[PrefixLength];
        if (await BoundedRead.FillAsync(context.Request.Body, head, timeout.Token, context.RequestAborted) < PrefixLength)
        {
            throw new NotOneMessageException();
        }

        return new Frame(head[0] != 0, BinaryPrimitives.ReadUInt32BigEndian(head.AsSpan(1)), deadline);
    }

    /// <summary>
    /// The message, read into one array of its length within what is left of the call's read timeout, which its prefix
    /// started; fails with <see cref="NotOneMessageException"/> when the call holds less or more than that one message.
    /// </summary>
    public static async Task<byte[]> MessageAsync(HttpContext context, Frame frame, TimeProvider clock)
    {
        var message = new byte[(int)frame.Length];
        var left = frame.Deadline - clock.GetUtcNow();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);
        timeout.CancelAfter(left > TimeSpan.FromMilliseconds(1) ? left : TimeSpan.FromMilliseconds(1));
        var body = context.Request.Body;
        if (await BoundedRead.FillAsync(body, message, timeout.Token, context.RequestAborted) < message.Length
            || await BoundedRead.FillAsync(body, new byte[1], timeout.Token, context.RequestAborted) > 0)
        {
            throw new NotOneMessageException();
        }

        return message;
    }

    public static bool IsGzip(HttpRequest request) => string.Equals(Gzip, Compression(request), StringComparison.OrdinalIgnoreCase);

    private static bool IsGrpc(string? contentType)
    {
        var mediaType = OtlpRequest.MediaType(contentType);
        return string.Equals(mediaType, "application/grpc", StringComparison.OrdinalIgnoreCase)
            || string.Equals(mediaType, "application/grpc+proto", StringComparison.OrdinalIgnoreCase);
    }

    private static bool KnownCompression(HttpRequest request)
    {
        var compression = Compression(request);
        return compression.Length == 0
            || string.Equals(Gzip, compression, StringComparison.OrdinalIgnoreCase)
            || string.Equals(Identity, compression, StringComparison.OrdinalIgnoreCase);
    }

    private static string Compression(HttpRequest request) => OtlpRequest.Header(request, "grpc-encoding")?.Trim() ?? string.Empty;
}
