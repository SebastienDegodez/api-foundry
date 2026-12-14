using System.Globalization;
using System.IO.Compression;
using Foundry.Application.Traffic;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.Api.Traffic;

/// <summary>
/// Reads an OTLP/HTTP request within its bounds (E2.1, §11 Innocuité): what refuses it before a byte of its body is read
/// (its path and method, media type, protobuf or JSON, and encoding, a declared <c>Content-Length</c> within the limit, a
/// token an administrator issued), then its body into one array of the declared length, within the read timeout, then
/// the bytes the reader parses, inflated when gzip, never past its inflation limit.
/// </summary>
internal static class OtlpRequest
{
    public const string Traces = "/v1/traces";
    public const string TokenHeader = "x-foundry-token";
    private const string Gzip = "gzip";
    private const string Identity = "identity";
    private const long LeastInflation = 1L << 20;

    /// <summary>
    /// Why the request is refused before its body is read, if it is; otherwise the team space its token designates, read
    /// once (the token hashed once): none for a token not issued, which the receiver answers 401.
    /// </summary>
    public static OtlpAnswer? Refusal(HttpRequest request, OtlpLimits limits, ITrafficTokensGateway tokens, out TeamSpaceId? teamSpace)
    {
        teamSpace = null;
        if (!IsTracesExport(request))
        {
            return OtlpAnswer.NotFound();
        }

        if (TraceEncodingOf(request) is null || !KnownEncoding(request))
        {
            return OtlpAnswer.Unsupported();
        }

        if (Chunked(request) || Header(request, "Content-Length") is null)
        {
            return OtlpAnswer.LengthRequired();
        }

        if (DeclaredLength(request) > limits.MaxRequestSize)
        {
            return OtlpAnswer.TooLarge();
        }

        teamSpace = TeamSpace(request, tokens);
        return null;
    }

    /// <summary>The bytes the request holds once read and inflated, reserved before it is read.</summary>
    public static long Reservation(HttpRequest request, OtlpLimits limits) =>
        DeclaredLength(request) + (IsGzip(request) ? InflationLimit(request, limits) : 0);

    /// <summary>How far a gzip request may inflate: its size times the ratio, within the limit.</summary>
    public static long InflationLimit(HttpRequest request, OtlpLimits limits) => InflationLimit(DeclaredLength(request), limits);

    /// <summary>How far a gzip body of that length may inflate: its length times the ratio, at least 1 MiB, within the limit.</summary>
    public static long InflationLimit(long length, OtlpLimits limits) =>
        Math.Min(limits.MaxDecompressedSize, Math.Max(LeastInflation, length * limits.MaxInflationRatio));

    /// <summary>
    /// The encoding of an OTLP/HTTP request by its media type: protobuf (<c>application/x-protobuf</c>) or JSON
    /// (<c>application/json</c>), its parameters ignored; none for another.
    /// </summary>
    public static TraceEncoding? TraceEncodingOf(HttpRequest request) =>
        MediaType(Header(request, "Content-Type"))?.ToLowerInvariant() switch
        {
            "application/x-protobuf" => TraceEncoding.Protobuf,
            "application/json" => TraceEncoding.Json,
            _ => null,
        };

    /// <summary>Whether an OTLP/HTTP request is in JSON, its answer then in JSON too.</summary>
    public static bool Json(HttpRequest request) => TraceEncodingOf(request) == TraceEncoding.Json;

    public static bool IsGzip(HttpRequest request) => string.Equals(Gzip, ContentEncoding(request), StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The body, read into one array of the declared length; fails with <see cref="ReadTimeoutException"/> when it does not
    /// arrive whole in time, with <see cref="ReadClosedException"/> when its sender closes it first. Kestrel reads an HTTP/1.1
    /// body to its <c>Content-Length</c> and no further, and fails one that ends first (an <see cref="IOException"/>): the
    /// array is then always filled, never overrun.
    /// </summary>
    public static async Task<byte[]> BodyAsync(HttpContext context, OtlpLimits limits)
    {
        var body = new byte[(int)DeclaredLength(context.Request)];
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);
        deadline.CancelAfter(limits.ReadTimeout);
        await BoundedRead.FillAsync(context.Request.Body, body, deadline.Token, context.RequestAborted);
        return body;
    }

    /// <summary>
    /// The bytes the reader parses, read only when the use case asks for them, once the token and the team space's
    /// reception are checked: the body, inflated when gzip, failing with <see cref="PayloadTooLargeException"/> past the
    /// inflation limit. The gzip header is read at once, a body that does not start with one failing with
    /// <see cref="InvalidDataException"/> or <see cref="EndOfStreamException"/>; the rest is inflated when asked, into
    /// one buffer of the inflation limit, sliced without a copy.
    /// </summary>
    public static Func<ReadOnlyMemory<byte>> Payload(byte[] body, bool gzip, long inflationLimit)
    {
        if (!gzip)
        {
            return () => body;
        }

        GzipHeader.Check(body);
        return () => Inflated(body, inflationLimit);
    }

    private static ReadOnlyMemory<byte> Inflated(byte[] body, long inflationLimit)
    {
        using var inflating = new GZipStream(new MemoryStream(body), CompressionMode.Decompress);
        var inflated = GC.AllocateUninitializedArray<byte>((int)inflationLimit);
        var length = inflating.ReadAtLeast(inflated, inflated.Length, throwOnEndOfStream: false);

        Span<byte> beyond = stackalloc byte[1];
        if (inflating.Read(beyond) > 0)
        {
            throw new PayloadTooLargeException();
        }

        return inflated.AsMemory(0, length);
    }

    /// <summary>The team space the request's token designates; none for a token missing, malformed or not issued.</summary>
    public static TeamSpaceId? TeamSpace(HttpRequest request, ITrafficTokensGateway tokens)
    {
        try
        {
            return tokens.TeamSpaceOf(new TrafficToken(Header(request, TokenHeader)));
        }
        catch (TrafficTokenInvalidException)
        {
            return null;
        }
    }

    public static bool IsTracesExport(HttpRequest request) =>
        string.Equals(Traces, request.Path.Value, StringComparison.Ordinal) && HttpMethods.IsPost(request.Method);

    /// <summary>The first value of a header, as vert.x's <c>getHeader</c> gives it; none when absent.</summary>
    public static string? Header(HttpRequest request, string name)
    {
        var values = request.Headers[name];
        return values.Count > 0 ? values[0] : null;
    }

    /// <summary>The media type of a <c>Content-Type</c>, its parameters dropped; none when absent.</summary>
    public static string? MediaType(string? contentType) => contentType?.Split(';', 2)[0].Trim();

    private static bool KnownEncoding(HttpRequest request)
    {
        var encoding = ContentEncoding(request);
        return encoding.Length == 0
            || string.Equals(Gzip, encoding, StringComparison.OrdinalIgnoreCase)
            || string.Equals(Identity, encoding, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>A request that declares its body chunked, of no length known before it is read.</summary>
    // Stryker disable once String : Kestrel drops the Content-Length of a chunked request, whose missing length answers 411 alike
    private static bool Chunked(HttpRequest request) => Header(request, "Transfer-Encoding") is not null;

    private static string ContentEncoding(HttpRequest request) => Header(request, "Content-Encoding")?.Trim() ?? string.Empty;

    private static long DeclaredLength(HttpRequest request) =>
        Header(request, "Content-Length") is { } declared
            && long.TryParse(declared.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var length)
            ? length
            : long.MaxValue;
}
