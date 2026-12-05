using System.Buffers;
using System.IO.Pipelines;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Connections;
using Microsoft.AspNetCore.Server.Kestrel.Core.Features;
using Microsoft.AspNetCore.Http.Features;

namespace Foundry.Api.Traffic;

/// <summary>
/// Serves HTTP/2 by prior knowledge and HTTP/1.1 on one port without TLS, as the Java gRPC receiver does (vert.x
/// <c>setHttp2ClearTextEnabled</c>), so that an HTTP/1.1 request there is answered 415 rather than dropped. Kestrel speaks
/// only HTTP/1.1 on a cleartext <c>Http1AndHttp2</c> endpoint, for want of ALPN: this connection middleware peeks at the
/// first bytes and, when they are the HTTP/2 connection preface, gives the connection the application protocol
/// <c>h2</c> that ALPN would have negotiated; the bytes stay unread for Kestrel.
/// Checked against Kestrel of ASP.NET Core 10.0 (runtime 10.0.15): its <c>HttpConnection</c> chooses HTTP/2 on an
/// <c>Http1AndHttp2</c> endpoint from <see cref="ITlsApplicationProtocolFeature"/> alone. The connection is not TLS for
/// all that: the receiver reads neither <c>:scheme</c> (kept <c>http</c>, <c>AllowAlternateSchemes</c>) nor
/// <c>HttpRequest.IsHttps</c>, which this feature would make true. Kestrel still logs at startup that HTTP/2 is disabled on
/// this endpoint; the receiver drops that one warning (<see cref="OtlpLoggers"/>). Check again on a Kestrel upgrade.
/// </summary>
internal static class Http2PriorKnowledge
{
    private static readonly byte[] Preface = "PRI * HTTP/2.0\r\n\r\nSM\r\n\r\n"u8.ToArray();

    public static async Task Detect(ConnectionContext connection, ConnectionDelegate next)
    {
        if (await StartsWithPreface(connection) is not { } http2)
        {
            return;
        }

        if (http2)
        {
            connection.Features.Set<ITlsConnectionFeature>(new Negotiated());
            connection.Features.Set<ITlsApplicationProtocolFeature>(new Negotiated());
        }

        await next(connection);
    }

    /// <summary>Whether the connection starts with the HTTP/2 preface; none when it closed first.</summary>
    private static async Task<bool?> StartsWithPreface(ConnectionContext connection)
    {
        var input = connection.Transport.Input;
        while (true)
        {
            ReadResult result;
            try
            {
                result = await input.ReadAsync(connection.ConnectionClosed);
            }
            catch (Exception closed) when (closed is OperationCanceledException or ConnectionAbortedException or IOException)
            {
                return null;
            }

            var buffer = result.Buffer;
            var seen = (int)Math.Min(buffer.Length, Preface.Length);
            var start = buffer.Slice(0, seen).ToArray();
            var matches = start.AsSpan().SequenceEqual(Preface.AsSpan(0, seen));
            if (!matches || seen == Preface.Length || result.IsCompleted || result.IsCanceled)
            {
                input.AdvanceTo(buffer.Start);
                return matches && seen == Preface.Length;
            }

            input.AdvanceTo(buffer.Start, buffer.End);
        }
    }

    /// <summary>The application protocol <c>h2</c>, as ALPN negotiates it, on a connection without a certificate.</summary>
    private sealed class Negotiated : ITlsConnectionFeature, ITlsApplicationProtocolFeature
    {
        public ReadOnlyMemory<byte> ApplicationProtocol { get; } = "h2"u8.ToArray();

        public X509Certificate2? ClientCertificate
        {
            get => null;
            set => throw new NotSupportedException();
        }

        public Task<X509Certificate2?> GetClientCertificateAsync(CancellationToken cancellationToken) => Task.FromResult<X509Certificate2?>(null);
    }
}
