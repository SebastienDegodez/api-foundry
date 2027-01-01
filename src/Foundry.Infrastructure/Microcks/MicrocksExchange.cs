using System.Net;
using Foundry.Application.Design.Published;
using Foundry.Infrastructure.Http;
using Foundry.Toolkit.JsonTrees;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// One exchange with Microcks or with the identity provider of its realm, body included, bounded by the timeout, within which a read that
/// meets a passing failure is asked once more (<see cref="ReadRetry"/>). No answer within the timeout, one longer than <see cref="OutsideAnswer.Longest"/> or an error status is
/// <see cref="MicrocksUnavailableException"/>; a status that refuses the person who asks is <see cref="MicrocksAccessRefusedException"/>.
/// </summary>
internal static class MicrocksExchange
{
    /// <summary>Redirects are not followed: a 3xx answer is an error status.</summary>
    private static readonly HttpClient Client = new(new ReadRetry(new SocketsHttpHandler { AllowAutoRedirect = false }, TimeProvider.System))
    {
        Timeout = Timeout.InfiniteTimeSpan,
        MaxResponseContentBufferSize = OutsideAnswer.Longest,
    };

    /// <summary>
    /// Sends the request: the caller's token cancels the exchange, the timeout still bounds it. None when <paramref name="isAbsent"/> says so
    /// of the status; <paramref name="isRefusal"/> tells the statuses that refuse the person.
    /// </summary>
    public static async Task<JsonTree?> SendAsync(
        HttpRequestMessage request, TimeSpan timeout, Func<HttpStatusCode, bool> isAbsent, Func<HttpStatusCode, bool> isRefusal, CancellationToken cancellation)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        deadline.CancelAfter(timeout);
        try
        {
            using var response = await Client.SendAsync(request, HttpCompletionOption.ResponseContentRead, deadline.Token).ConfigureAwait(false);
            if (isAbsent(response.StatusCode))
            {
                return null;
            }
            if (isRefusal(response.StatusCode))
            {
                throw new MicrocksAccessRefusedException();
            }
            if (!response.IsSuccessStatusCode)
            {
                throw new MicrocksUnavailableException();
            }
            var body = await response.Content.ReadAsByteArrayAsync(deadline.Token).ConfigureAwait(false);
            return JsonTree.Read(ResponseText.Of(body, response.Content.Headers.NonValidated.TryGetValues("Content-Type", out var type) ? type.ToString() : null));
        }
        catch (Exception unreachable) when ((unreachable is HttpRequestException or OperationCanceledException or FormatException or IOException) && !cancellation.IsCancellationRequested)
        {
            throw new MicrocksUnavailableException(unreachable);
        }
    }
}
