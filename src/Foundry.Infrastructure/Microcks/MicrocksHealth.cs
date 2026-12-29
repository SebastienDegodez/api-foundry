using Foundry.Toolkit.Addresses;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// Whether the instance's Microcks answers, by a <c>GET</c> of its <c>/api/health</c> within the timeout (a success
/// status). An address Foundry cannot ask gives no answer (<see langword="null"/>): its state is unknown, never a server
/// error. Redirects are not followed. A cancelled caller is not an unreachable Microcks: the cancellation propagates.
/// </summary>
internal sealed class MicrocksHealth(string url, TimeSpan timeout)
{
    /// <summary>One client for the instance, renewing its connections so that a moved Microcks is found again.</summary>
    private static readonly HttpClient Client = new(new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        PooledConnectionLifetime = TimeSpan.FromMinutes(5),
    })
    {
        Timeout = Timeout.InfiniteTimeSpan,
    };

    private readonly Uri? health = HttpAddresses.Of(url) is { } microcks ? new MicrocksAddress(microcks).Of("/api/health") : null;

    public async Task<bool?> AnswersAsync(CancellationToken cancellation)
    {
        if (health is null)
        {
            return null;
        }

        using var bounded = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        bounded.CancelAfter(timeout);
        try
        {
            using var response = await Client.GetAsync(health, HttpCompletionOption.ResponseHeadersRead, bounded.Token);
            return response.IsSuccessStatusCode;
        }
        catch (Exception unreachable) when (unreachable is HttpRequestException or OperationCanceledException && !cancellation.IsCancellationRequested)
        {
            return false;
        }
    }
}
