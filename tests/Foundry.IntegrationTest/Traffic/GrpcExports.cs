using System.Buffers.Binary;
using System.Net;
using System.Net.Http.Headers;

namespace Foundry.IntegrationTest.Traffic;

/// <summary>
/// What a Collector's <c>otlp</c> exporter sends Foundry's gRPC receiver in the integration tests (E2.1): the gRPC call
/// <c>TraceService/Export</c> over HTTP/2 without TLS, its one message prefixed by its compressed flag and its length,
/// with a team token.
/// </summary>
internal static class GrpcExports
{
    public const string Export = "/opentelemetry.proto.collector.trace.v1.TraceService/Export";
    public const int Ok = 0;
    public const int InvalidArgument = 3;
    public const int ResourceExhausted = 8;
    public const int Unimplemented = 12;
    public const int Unavailable = 14;
    public const int Unauthenticated = 16;

    /// <summary>The answer of a call: its HTTP status, gRPC status, message and details, body and media type.</summary>
    public sealed record Answer(int HttpStatus, int GrpcStatus, string Message, byte[]? Details, byte[] Body, string? ContentType);

    /// <summary>One framed message, plain.</summary>
    public static byte[] Framed(byte[] message) => Framed(false, message.Length, message);

    /// <summary>A prefix, its compressed flag and declared length, then these bytes.</summary>
    public static byte[] Framed(bool compressed, long length, byte[] bytes)
    {
        var framed = new byte[5 + bytes.Length];
        framed[0] = (byte)(compressed ? 1 : 0);
        BinaryPrimitives.WriteUInt32BigEndian(framed.AsSpan(1), (uint)length);
        bytes.CopyTo(framed, 5);
        return framed;
    }

    /// <summary>An HTTP/2 client without TLS, by prior knowledge, as a Collector's gRPC exporter connects.</summary>
    public static HttpClient Client(SocketsHttpHandler? handler = null) =>
        new(handler ?? new SocketsHttpHandler())
        {
            DefaultRequestVersion = HttpVersion.Version20,
            DefaultVersionPolicy = HttpVersionPolicy.RequestVersionExact,
            Timeout = TimeSpan.FromSeconds(30),
        };

    /// <summary>The call of Export to that port, with this token and body, and these more header names and values.</summary>
    public static HttpRequestMessage Call(int port, string? token, HttpContent body, params string[] headers) =>
        Call(port, Export, token, body, headers);

    /// <summary>The call of that method to that port, with this token and body, and these more header names and values.</summary>
    public static HttpRequestMessage Call(int port, string method, string? token, HttpContent body, params string[] headers)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"http://{OtlpExports.Loopback}:{port}{method}")
        {
            Version = HttpVersion.Version20,
            VersionPolicy = HttpVersionPolicy.RequestVersionExact,
            Content = body,
        };
        body.Headers.ContentType ??= new MediaTypeHeaderValue("application/grpc");
        request.Headers.TryAddWithoutValidation("te", "trailers");
        if (token is not null)
        {
            request.Headers.TryAddWithoutValidation("x-foundry-token", token);
        }

        for (var index = 0; index + 1 < headers.Length; index += 2)
        {
            request.Headers.TryAddWithoutValidation(headers[index], headers[index + 1]);
        }

        return request;
    }

    /// <summary>Calls Export with this token and body, and these more header names and values.</summary>
    public static Task<Answer> ExportAsync(int port, string? token, byte[] body, params string[] headers) =>
        CallAsync(port, Export, token, new ByteArrayContent(body), headers);

    /// <summary>Calls that method with this token and body, and these more header names and values.</summary>
    public static async Task<Answer> CallAsync(int port, string method, string? token, HttpContent body, params string[] headers)
    {
        using var client = Client();
        using var request = Call(port, method, token, body, headers);
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        var received = await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);
        var status = response.Headers.Contains("grpc-status") ? response.Headers : response.TrailingHeaders;
        return new Answer(
            (int)response.StatusCode,
            int.Parse(status.GetValues("grpc-status").First(), System.Globalization.CultureInfo.InvariantCulture),
            status.TryGetValues("grpc-message", out var message) ? message.First() : string.Empty,
            status.TryGetValues("grpc-status-details-bin", out var details) ? FromBase64(details.First()) : null,
            received,
            response.Content.Headers.ContentType?.MediaType);
    }

    /// <summary>Whether these bytes hold that part.</summary>
    public static bool Contains(byte[] bytes, byte[] part) => bytes.AsSpan().IndexOf(part) >= 0;

    private static byte[] FromBase64(string unpadded) => Convert.FromBase64String(unpadded.PadRight(unpadded.Length + ((4 - (unpadded.Length % 4)) % 4), '='));
}
