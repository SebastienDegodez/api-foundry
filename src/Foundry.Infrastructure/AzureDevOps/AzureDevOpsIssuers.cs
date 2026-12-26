using System.Net;
using System.Text.Json;
using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.Security;
using Microsoft.Extensions.Configuration;

namespace Foundry.Infrastructure.AzureDevOps;

/// <summary>
/// The issuers of the OIDC tokens of the pipelines of Azure DevOps (EP-007), one for each organisation: <c>https://vstoken.dev.azure.com/</c>, or the
/// address of <c>foundry.azure-devops.pipelines-issuer</c>, then the identifier of the organisation. Nobody types this address nor sends it. What
/// an issuer publishes is read as OpenID Connect Discovery says, its keys at the address it names: on the public network by <c>https</c> alone
/// (<see cref="PublicNetworkChannel"/>), through the outgoing proxy when there is one, no redirection followed, each answer bounded in time and
/// in size. A simulated issuer on this very machine is reached by <c>http</c>.
/// </summary>
internal sealed class AzureDevOpsIssuers : IForgeIssuersGateway, IDisposable
{
    /// <summary>The setting of the address every issuer begins with.</summary>
    public const string Setting = "foundry.azure-devops.pipelines-issuer";

    /// <summary>The most Foundry reads of one answer.</summary>
    internal const long LargestAnswer = 1024 * 1024;

    private const string Standard = "https://vstoken.dev.azure.com";

    /// <summary>How long Foundry waits for one answer, its body included.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    private readonly string platform;
    private readonly IForgeLog log;
    private readonly HttpClient channel;

    public AzureDevOpsIssuers(string platform, IForgeLog log)
        : this(platform, log, ChannelOf(platform), Patience)
    {
    }

    internal AzureDevOpsIssuers(string platform, IForgeLog log, HttpMessageHandler channel, TimeSpan patience)
    {
        this.platform = platform;
        this.log = log;
        this.channel = new HttpClient(channel) { Timeout = patience, MaxResponseContentBufferSize = LargestAnswer };
    }

    /// <summary>The address every issuer begins with, without its closing slash; one that is none stops the start, naming its setting.</summary>
    public static string PlatformOf(IConfiguration configuration) =>
        IssuerAddress.Written(configuration, Setting, "the issuers of the pipelines of Azure DevOps begin with it") ?? Standard;

    public string AddressOf(ForgeOrganisationId organisation) => platform + "/" + organisation.Text;

    public async Task RequireAsync(ForgeOrganisationId organisation, CancellationToken cancellationToken)
    {
        var issuer = AddressOf(organisation);
        using var published = await ReadAsync(issuer + "/.well-known/openid-configuration", cancellationToken).ConfigureAwait(false) ?? throw new ForgeOrganisationNotFoundException();
        using var keys = TextIn(published.RootElement, "issuer") == issuer && TextIn(published.RootElement, "jwks_uri") is { } address && IsSecure(address)
            ? await ReadAsync(address, cancellationToken).ConfigureAwait(false)
            : null;
        if (keys is null || !HoldsAKey(keys.RootElement))
        {
            throw new ForgeIssuerMismatchException();
        }
    }

    public void Dispose() => channel.Dispose();

    private static HttpMessageHandler ChannelOf(string platform) => platform.StartsWith("https:", StringComparison.OrdinalIgnoreCase)
        ? PublicNetworkChannel.Create()
        : new SocketsHttpHandler { AllowAutoRedirect = false };

    private static bool IsSecure(string address) => Uri.TryCreate(address, UriKind.Absolute, out var keys) && ForgeHttp.Secure(keys);

    /// <summary>What is published at this address; none when the server says that nothing is there.</summary>
    private async Task<JsonDocument?> ReadAsync(string address, CancellationToken cancellationToken)
    {
        try
        {
            using var answer = await channel.GetAsync(new Uri(address), cancellationToken).ConfigureAwait(false);
            if (answer.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone)
            {
                return null;
            }

            RequireAnAnswer(answer);
            return JsonDocument.Parse(await answer.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false));
        }
        catch (JsonException)
        {
            throw new ForgeIssuerMismatchException();
        }
        catch (HttpRequestException tooLong) when (tooLong.HttpRequestError == HttpRequestError.ConfigurationLimitExceeded)
        {
            throw new ForgeIssuerMismatchException();
        }
        catch (Exception unanswered) when (ForgeHttp.Unanswered(unanswered) && !cancellationToken.IsCancellationRequested)
        {
            log.Warn($"the issuer of the pipelines of Azure DevOps at {address} gave no answer: {unanswered.Message}");
            throw new ForgeIssuerUnreachableException(unanswered);
        }
    }

    /// <summary>
    /// Refuses an answer that is none: a failure of the server, or whoever stands before it asking to come back, to sign in or refusing the way
    /// says nothing of the organisation; any other one, a redirection included, is not what an issuer answers.
    /// </summary>
    private static void RequireAnAnswer(HttpResponseMessage answer)
    {
        if (answer.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden or HttpStatusCode.ProxyAuthenticationRequired or HttpStatusCode.RequestTimeout
            or HttpStatusCode.TooManyRequests or >= HttpStatusCode.InternalServerError)
        {
            throw new HttpRequestException($"it answered {(int)answer.StatusCode}", null, answer.StatusCode);
        }

        if (answer.StatusCode != HttpStatusCode.OK)
        {
            throw new ForgeIssuerMismatchException();
        }
    }

    private static string? TextIn(JsonElement published, string name) =>
        published.ValueKind == JsonValueKind.Object && published.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    /// <summary>Whether these keys hold one that may sign a token: an RSA one, not reserved to encryption.</summary>
    private static bool HoldsAKey(JsonElement published) =>
        published.ValueKind == JsonValueKind.Object && published.TryGetProperty("keys", out var keys) && keys.ValueKind == JsonValueKind.Array
        && keys.EnumerateArray().Any(key => TextIn(key, "kty") == "RSA" && TextIn(key, "use") is null or "sig");
}
