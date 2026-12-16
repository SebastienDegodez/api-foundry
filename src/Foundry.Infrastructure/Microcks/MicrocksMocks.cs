using System.Net.Http.Headers;
using System.Text;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// Adapter of <see cref="IMicrocksMocksGateway"/> (FR-105, EP-001-S08): sends the request of an example from the Foundry
/// server to the mock of its API in Microcks and brings back its answer as it is, its status, its media type and its body
/// as text, whatever the status. The address is the mock's followed by the route of the example (<see cref="MockCall"/>): a
/// route that would leave the mock is never sent. Only the headers of the example go, never <c>Authorization</c>,
/// <c>Cookie</c>, <c>Host</c>, a hop-by-hop header nor any token, the person's or the service's; no redirect is followed,
/// no cookie kept. One attempt, bounded by <c>foundry.microcks.timeout</c>, and the body read up to
/// <see cref="BodyBound"/>: a connection refused, a host unknown, the delay passed or a body beyond the bound is
/// <see cref="MockUnreachableException"/>, never an answer made up nor cut.
/// </summary>
internal sealed class MicrocksMocks(TimeSpan timeout) : IMicrocksMocksGateway
{
    /// <summary>The most bytes of an answer read: 1 MiB.</summary>
    internal const int BodyBound = 1024 * 1024;

    private static readonly HttpClient Client = new(new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false })
    {
        Timeout = Timeout.InfiniteTimeSpan,
    };

    /// <summary>The headers the relay never sends: credentials, the host, the length it computes, and the hop-by-hop ones.</summary>
    private static readonly HashSet<string> Withheld = new(StringComparer.OrdinalIgnoreCase)
    {
        "Authorization", "Proxy-Authorization", "Cookie", "Host", "Content-Length",
        "Connection", "Keep-Alive", "Proxy-Connection", "TE", "Trailer", "Transfer-Encoding", "Upgrade",
    };

    public async ValueTask<MockAnswer> SendAsync(Uri mock, ImportedExampleRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var call = MockCall.Of(mock, new ExampleRoute(request.Path, request.Query))
            ?? throw new ArgumentException("the route of the example leaves the mock", nameof(request));
        using var message = MessageOf(call, request);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout);
        try
        {
            using var response = await Client.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, deadline.Token).ConfigureAwait(false);
            var body = await BoundedAsync(response.Content, deadline.Token).ConfigureAwait(false);
            var mediaType = response.Content.Headers.ContentType?.ToString();
            return new MockAnswer((int)response.StatusCode, mediaType, ResponseText.Of(body, mediaType));
        }
        catch (Exception unreachable) when (unreachable is HttpRequestException or OperationCanceledException or IOException && !cancellationToken.IsCancellationRequested)
        {
            throw new MockUnreachableException();
        }
    }

    /// <summary>The request of the example to the address of the call: its verb, its headers but those withheld, its body as text.</summary>
    private static HttpRequestMessage MessageOf(MockCall call, ImportedExampleRequest request)
    {
        var message = new HttpRequestMessage(new HttpMethod(request.Method), call.Address);
        if (request.Body.Length > 0)
        {
            message.Content = new ByteArrayContent(Encoding.UTF8.GetBytes(request.Body));
        }

        foreach (var (name, value) in request.Headers.Where(header => !Withheld.Contains(header.Key)))
        {
            Add(message, name, value);
        }

        return message;
    }

    /// <summary>A header of the request, or of its content when it describes the body; a header of the content without a body is dropped.</summary>
    private static void Add(HttpRequestMessage message, string name, string value)
    {
        if (!message.Headers.TryAddWithoutValidation(name, value))
        {
            message.Content?.Headers.TryAddWithoutValidation(name, value);
        }
    }

    /// <summary>The body of the answer, read up to the bound; beyond it, the mock is out of reach rather than cut.</summary>
    private static async Task<byte[]> BoundedAsync(HttpContent content, CancellationToken cancellationToken)
    {
        await using var stream = await content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var read = new MemoryStream();
        var buffer = new byte[81920];
        int count;
        while ((count = await stream.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
        {
            read.Write(buffer, 0, count);
            if (read.Length > BodyBound)
            {
                throw new IOException("the answer of the mock is beyond " + BodyBound + " bytes");
            }
        }

        return read.ToArray();
    }
}
