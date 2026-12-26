using System.Text;
using Foundry.Application.ClientGeneration;
using Foundry.Infrastructure.Http;
using Foundry.Infrastructure.OpenApi;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// Reads the contract published at an address, without signing in. The answer is bounded in size
/// (<see cref="ReadingLimits.Characters"/>) and in time, body, redirections and second attempt (<see cref="ReadRetry"/>)
/// included; a redirection from https to http is not followed. Text is UTF-8, as for a file.
/// </summary>
internal sealed class ContractDownload(TimeSpan patience) : IDisposable
{
    /// <summary>How long a person waits for a contract at most.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private static readonly UTF8Encoding Strict = new(false, true);

    private readonly HttpClient client = new(new ReadRetry(new SocketsHttpHandler { ConnectTimeout = patience }, TimeProvider.System))
    {
        Timeout = patience,
        MaxResponseContentBufferSize = ReadingLimits.Characters,
    };

    /// <summary>The text of the contract; refused with <see cref="ContractDownloadRefusedException"/>.</summary>
    public async Task<string> ReadAsync(Uri address, CancellationToken cancellationToken)
    {
        try
        {
            using var answer = await client.GetAsync(address, cancellationToken).ConfigureAwait(false);
            if (!answer.IsSuccessStatusCode)
            {
                throw new ContractDownloadRefusedException((answer.RequestMessage?.RequestUri ?? address).Host, ContractDownloadRefusedException.Refused, (int)answer.StatusCode, null);
            }
            return Strict.GetString(await answer.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false));
        }
        catch (HttpRequestException large) when (large.HttpRequestError == HttpRequestError.ConfigurationLimitExceeded)
        {
            throw new ContractDownloadRefusedException(address.Host, ContractDownloadRefusedException.TooLarge, null, large);
        }
        catch (DecoderFallbackException binary)
        {
            throw new ContractDownloadRefusedException(address.Host, ContractDownloadRefusedException.NotText, null, binary);
        }
        catch (Exception unreachable) when (unreachable is HttpRequestException or OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            throw new ContractDownloadRefusedException(address.Host, ContractDownloadRefusedException.Unreachable, null, unreachable);
        }
    }

    public void Dispose() => client.Dispose();
}
