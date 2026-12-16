using System.Net.Http.Headers;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// Adapter of <see cref="IMicrocksMocksGateway"/> (FR-105, EP-001-S08): sends the request of an example to the mock of an
/// API in Microcks, at the address of its mock and under it only (<see cref="MockCall"/>), and brings back the answer of the
/// mock as it is: its status, whatever it is, its media type and its body as text. One static client, which follows no
/// redirect, keeps no cookie and sends no credential: neither the service account of Foundry nor the token of the person
/// who tries. It sends only the headers the example declares, never <c>Authorization</c>, <c>Cookie</c>, <c>Host</c> nor a
/// hop-by-hop header. The exchange, body included, is bounded by <c>foundry.microcks.timeout</c>, and the body read by
/// <see cref="BodyBound"/>: no answer within the timeout, an answer beyond the bound, a connection refused or a name that
/// does not resolve is <see cref="MockUnreachableException"/>; no answer is invented nor cut.
/// </summary>
internal sealed class MicrocksMocks(TimeSpan timeout) : IMicrocksMocksGateway
{
    /// <summary>The most bytes of the body of an answer read: 1 MiB.</summary>
    public const int BodyBound = 1024 * 1024;

    private static readonly HttpClient Client = new(new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false, Credentials = null, PreAuthenticate = false })
    {
        Timeout = Timeout.InfiniteTimeSpan,
        MaxResponseContentBufferSize = BodyBound,
    };

    /// <summary>The headers never sent: credentials, the host, and the hop-by-hop headers the client writes itself.</summary>
    private static readonly HashSet<string> Withheld = new(StringComparer.OrdinalIgnoreCase)
    {
        "Authorization", "Proxy-Authorization", "Cookie", "Cookie2", "Host", "Connection", "Keep-Alive", "Proxy-Connection", "TE", "Trailer",
        "Transfer-Encoding", "Upgrade", "Content-Length", "Expect",
    };

    public async Task<MockAnswer> SendAsync(Uri mock, ImportedExampleRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var call = MockCall.Of(mock, request.Path, request.Query)
            ?? throw new ArgumentException("the request of the example leaves the mock " + mock, nameof(request));
        using var message = Message(call, request);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout);
        try
        {
            using var response = await Client.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, deadline.Token).ConfigureAwait(false);
            var body = await BoundedAsync(response.Content, deadline.Token).ConfigureAwait(false);
            var type = response.Content.Headers.ContentType;
            return new MockAnswer((int)response.StatusCode, type?.MediaType ?? string.Empty, ResponseText.Of(body, type?.ToString()));
        }
        catch (Exception unreachable) when ((unreachable is HttpRequestException or OperationCanceledException or IOException) && !cancellationToken.IsCancellationRequested)
        {
            throw new MockUnreachableException(unreachable);
        }
    }

    private static HttpRequestMessage Message(MockCall call, ImportedExampleRequest request)
    {
        var message = new HttpRequestMessage(new HttpMethod(request.Method), call.Address);
        if (request.Body.Length > 0)
        {
            message.Content = new StringContent(request.Body);
            message.Content.Headers.ContentType = null;
        }

        foreach (var (name, value) in request.Headers.Where(header => !Withheld.Contains(header.Key)))
        {
            if (!message.Headers.TryAddWithoutValidation(name, value))
            {
                message.Content?.Headers.TryAddWithoutValidation(name, value);
            }
        }

        return message;
    }

    /// <summary>The body of the answer, read up to the bound; beyond it, the mock is out of reach: no answer is cut.</summary>
    private static async Task<byte[]> BoundedAsync(HttpContent content, CancellationToken cancellationToken)
    {
        if (content.Headers.ContentLength > BodyBound)
        {
            throw new IOException($"the answer of the mock is beyond {BodyBound} bytes");
        }

        await using var stream = await content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var read = new MemoryStream();
        var buffer = new byte[81920];
        int count;
        while ((count = await stream.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
        {
            if (read.Length + count > BodyBound)
            {
                throw new IOException($"the answer of the mock is beyond {BodyBound} bytes");
            }

            read.Write(buffer, 0, count);
        }

        return read.ToArray();
    }
}
