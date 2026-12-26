using System.Net;
using System.Text;
using Foundry.Application.ClientGeneration;
using Foundry.Infrastructure.Http;
using Foundry.Infrastructure.OpenApi;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// Reads the contract published at an address, without signing in. Each address, the one given and those it redirects to, must
/// be one nobody on the way can change (<see cref="Accepts"/>). The answer is bounded in size
/// (<see cref="ReadingLimits.Characters"/>), and the whole reading in time, redirections, second attempt
/// (<see cref="ReadRetry"/>) and body included. Text is UTF-8, as for a file.
/// </summary>
internal sealed class ContractDownload(TimeSpan patience) : IDisposable
{
    /// <summary>How long a person waits for a contract at most.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private const int Redirections = 5;

    private static readonly UTF8Encoding Strict = new(false, true);

    private readonly HttpClient client = new(new ReadRetry(new SocketsHttpHandler { AllowAutoRedirect = false, Proxy = new ProxyOfOthers(), ConnectTimeout = patience }, TimeProvider.System))
    {
        Timeout = Timeout.InfiniteTimeSpan, // the token of ReadAsync bounds the whole reading
    };

    /// <summary>Whether a contract is read there: https, or http on this very machine, without a user nor a password.</summary>
    public static bool Accepts(Uri address) =>
        address.UserInfo.Length == 0 && (address.Scheme == Uri.UriSchemeHttps || (address.Scheme == Uri.UriSchemeHttp && address.IsLoopback));

    /// <summary>The text of the contract; refused with <see cref="ContractDownloadRefusedException"/>.</summary>
    public async Task<string> ReadAsync(Uri address, CancellationToken cancellationToken)
    {
        using var bounded = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        bounded.CancelAfter(patience);
        var asked = address;
        try
        {
            for (var left = Redirections; ; left--)
            {
                using var answer = await client.GetAsync(asked, HttpCompletionOption.ResponseHeadersRead, bounded.Token).ConfigureAwait(false);
                if (left == 0 || RedirectionOf(answer, asked) is not { } next)
                {
                    return await TextAsync(answer, asked.Host, bounded.Token).ConfigureAwait(false);
                }
                asked = Accepts(next) ? next : throw new ContractDownloadRefusedException(asked.Host, ContractDownloadRefusedException.Redirected, null, null);
            }
        }
        catch (Exception unreachable) when (unreachable is HttpRequestException or IOException or OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            throw new ContractDownloadRefusedException(asked.Host, ContractDownloadRefusedException.Unreachable, null, unreachable);
        }
    }

    public void Dispose() => client.Dispose();

    private static Uri? RedirectionOf(HttpResponseMessage answer, Uri asked) =>
        answer.StatusCode is HttpStatusCode.MovedPermanently or HttpStatusCode.Found or HttpStatusCode.SeeOther or HttpStatusCode.TemporaryRedirect or HttpStatusCode.PermanentRedirect
        && answer.Headers.Location is { } location
            ? new Uri(asked, location)
            : null;

    private static async Task<string> TextAsync(HttpResponseMessage answer, string host, CancellationToken cancellationToken)
    {
        if (!answer.IsSuccessStatusCode)
        {
            throw new ContractDownloadRefusedException(host, ContractDownloadRefusedException.Refused, (int)answer.StatusCode, null);
        }
        try
        {
            await answer.Content.LoadIntoBufferAsync(ReadingLimits.Characters, cancellationToken).ConfigureAwait(false);
            var text = Strict.GetString(await answer.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false));
            return text.TrimStart().StartsWith('<') ? throw new ContractDownloadRefusedException(host, ContractDownloadRefusedException.WebPage, null, null) : text;
        }
        catch (HttpRequestException large) when (large.HttpRequestError == HttpRequestError.ConfigurationLimitExceeded)
        {
            throw new ContractDownloadRefusedException(host, ContractDownloadRefusedException.TooLarge, null, large);
        }
        catch (DecoderFallbackException binary)
        {
            throw new ContractDownloadRefusedException(host, ContractDownloadRefusedException.NotText, null, binary);
        }
    }

    /// <summary>The proxy of the machine, for the other machines alone: what is asked of this one stays on it.</summary>
    private sealed class ProxyOfOthers : IWebProxy
    {
        public ICredentials? Credentials
        {
            get => HttpClient.DefaultProxy.Credentials;
            set => throw new NotSupportedException();
        }

        public Uri? GetProxy(Uri destination) => HttpClient.DefaultProxy.GetProxy(destination);

        public bool IsBypassed(Uri host) => host.IsLoopback || HttpClient.DefaultProxy.IsBypassed(host);
    }
}
