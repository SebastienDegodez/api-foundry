using System.Diagnostics;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Infrastructure.Microcks;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IRecettesGateway"/> (FR-502, NFR-04), for the command line alone, on the machine of the person: sends a
/// request to a recette, at the address of the call the domain decided, over https, and brings back its answer as it is. A
/// write leaves once, whatever the connection does (<see cref="Once"/>); .NET may send a reading again when the connection closes
/// before any answer. It follows no redirect, keeps no cookie, gives no credential of the machine and writes no trace header; through a proxy, the
/// secret is inside the TLS exchange, as no header that .NET writes in the request of the tunnel carries it (<c>HttpHeaders</c> of
/// the domain). Nothing of the exchange is in what it throws: a <see cref="RecetteUnreachableException"/>
/// says why there is no answer, without its cause. The exchange, body included, is bounded by <paramref name="timeout"/>, and
/// the body read by <see cref="BodyBound"/>.
/// </summary>
internal sealed class HttpRecettes(TimeSpan timeout) : IRecettesGateway
{
    /// <summary>The most bytes of the body of an answer read: 1 MiB, as of a mock.</summary>
    internal const int BodyBound = MicrocksMocks.BodyBound;

    private static readonly HttpClient Client = new(new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false,
        Credentials = null,
        PreAuthenticate = false,
        ActivityHeadersPropagator = DistributedContextPropagator.CreateNoOutputPropagator(),
    })
    {
        Timeout = Timeout.InfiniteTimeSpan,
    };

    public async Task<MockAnswer> SendAsync(RecetteCall call, MockRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(call);
        ArgumentNullException.ThrowIfNull(request);
        using var message = Once(TargetMessages.Of(call.Address, request, request.Headers));
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout);
        try
        {
            using var response = await Client.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, deadline.Token).ConfigureAwait(false);
            var body = await TargetMessages.BodyAsync(response.Content, BodyBound, deadline.Token).ConfigureAwait(false)
                ?? throw new RecetteUnreachableException(RecetteFailure.TooLarge);
            var type = response.Content.Headers.ContentType;
            return new MockAnswer((int)response.StatusCode, type?.MediaType ?? string.Empty, ResponseText.Of(body, type?.ToString()));
        }
        catch (Exception failed) when (failed is HttpRequestException or OperationCanceledException or IOException)
        {
            cancellationToken.ThrowIfCancellationRequested();
            throw new RecetteUnreachableException(FailureOf(failed));
        }
    }

    /// <summary>
    /// The message, that .NET sends once when it may write: <see cref="SocketsHttpHandler"/> sends a request again, three times, when
    /// the connection closes before any answer, but never once it has begun to send a content, even an empty one
    /// (<c>Content-Length: 0</c>, no body).
    /// </summary>
    private static HttpRequestMessage Once(HttpRequestMessage message)
    {
        if (message.Method != HttpMethod.Get && message.Method != HttpMethod.Head)
        {
            message.Content ??= new ByteArrayContent([]);
        }

        return message;
    }

    private static RecetteFailure FailureOf(Exception failed) => failed switch
    {
        OperationCanceledException => RecetteFailure.TooSlow,
        HttpRequestException { HttpRequestError: HttpRequestError.SecureConnectionError } => RecetteFailure.Untrusted,
        HttpRequestException { HttpRequestError: HttpRequestError.NameResolutionError or HttpRequestError.ConnectionError or HttpRequestError.ProxyTunnelError } => RecetteFailure.NoAnswer,
        _ => RecetteFailure.Interrupted,
    };
}
