using System.Net.Http.Headers;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// Adapter of <see cref="IMicrocksMocksGateway"/> (FR-105, EP-001-S08): sends a request to the mock of
/// an API in Microcks, at the address of the call the domain decided (<see cref="MockCall"/>) and nowhere else, and
/// brings back the answer of the mock as it is: its status, whatever it is, its media type and its body as text; it
/// decides no address of its own. One static client, which follows no redirect, keeps no cookie and sends no
/// credential: neither the service account of Foundry nor the token of the person who tries. It sends only the headers
/// of the request, never <c>Authorization</c>, <c>Cookie</c>, <c>Host</c> nor a hop-by-hop header. The exchange,
/// body included, is bounded by <c>foundry.microcks.timeout</c>, and the body read by <see cref="BodyBound"/>: no
/// answer within the timeout, an answer beyond the bound, a connection refused or a name that does not resolve is
/// <see cref="MockUnreachableException"/>; no answer is invented nor cut.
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

    public async Task<MockAnswer> SendAsync(MockCall call, MockRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(call);
        ArgumentNullException.ThrowIfNull(request);
        using var message = TargetMessages.Of(call.Address, request, request.Headers.Where(header => !Withheld.Contains(header.Key)));
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout);
        try
        {
            using var response = await Client.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, deadline.Token).ConfigureAwait(false);
            var body = await TargetMessages.BodyAsync(response.Content, BodyBound, deadline.Token).ConfigureAwait(false)
                ?? throw new IOException($"the answer of the mock is beyond {BodyBound} bytes");
            var type = response.Content.Headers.ContentType;
            return new MockAnswer((int)response.StatusCode, type?.MediaType ?? string.Empty, ResponseText.Of(body, type?.ToString()));
        }
        catch (Exception unreachable) when ((unreachable is HttpRequestException or OperationCanceledException or IOException) && !cancellationToken.IsCancellationRequested)
        {
            throw new MockUnreachableException(unreachable);
        }
    }
}
