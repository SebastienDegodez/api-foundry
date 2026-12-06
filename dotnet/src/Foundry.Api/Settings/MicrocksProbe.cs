using Foundry.Infrastructure.Microcks;

namespace Foundry.Api.Settings;

/// <summary>
/// The Microcks of the instance as zone 6 of the Settings screen shows it (PRD §19, NFR-003): none configured; configured
/// and answering or not, by a <c>GET</c> of its <c>/api/health</c> within the timeout (a success status); or configured with
/// an address Foundry cannot ask, whose state is unknown (<c>reachable</c> null), never a server error. Foundry only reads
/// it: a Microcks outage never reaches Foundry's own probes (PRD §11 Innocuité).
/// </summary>
internal sealed class MicrocksProbe(string? url, string serviceAccount, TimeSpan timeout)
{
    /// <summary>Redirects are not followed, as Java's <c>HttpClient</c> does not.</summary>
    private static readonly HttpClient Client = new(new SocketsHttpHandler { AllowAutoRedirect = false }) { Timeout = Timeout.InfiniteTimeSpan };

    private readonly Uri? health = url is null || HttpAddresses.Of(url) is null ? null : new Uri(url.TrimEnd('/') + "/api/health", UriKind.Absolute);

    public async Task<MicrocksConnectionView> ConnectionAsync(CancellationToken cancellation)
    {
        if (url is null)
        {
            return new MicrocksConnectionView(false, null, null, false);
        }

        return new MicrocksConnectionView(true, url, serviceAccount, health is null ? null : await AnswersAsync(health, cancellation));
    }

    private async Task<bool> AnswersAsync(Uri address, CancellationToken cancellation)
    {
        using var bounded = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        bounded.CancelAfter(timeout);
        try
        {
            using var response = await Client.GetAsync(address, HttpCompletionOption.ResponseHeadersRead, bounded.Token);
            return response.IsSuccessStatusCode;
        }
        catch (Exception unreachable) when (unreachable is HttpRequestException or OperationCanceledException && !cancellation.IsCancellationRequested)
        {
            return false;
        }
    }
}
