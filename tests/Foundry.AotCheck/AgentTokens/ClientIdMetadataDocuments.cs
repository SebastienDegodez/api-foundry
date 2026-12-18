using Microsoft.Extensions.Logging.Abstractions;
using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using OpenIddict.Core;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Foundry.AotCheck.AgentTokens;

/// <summary>The fields of a Client ID Metadata Document (draft-ietf-oauth-client-id-metadata-document) Foundry reads.</summary>
internal sealed record ClientMetadata(
    [property: JsonPropertyName("client_id")] string? ClientId,
    [property: JsonPropertyName("client_name")] string? ClientName,
    [property: JsonPropertyName("redirect_uris")] string[]? RedirectUris,
    [property: JsonPropertyName("token_endpoint_auth_method")] string? TokenEndpointAuthMethod);

[JsonSerializable(typeof(ClientMetadata))]
internal sealed partial class ClientMetadataJson : JsonSerializerContext;

/// <summary>
/// Resolves an MCP client that names itself by the https URL of its metadata document, as the MCP specification recommends
/// (#694 Q4). OpenIddict has no native support (openiddict-core issue 2552, open): the application store calls this.
/// The document is the registration: a public client (no secret, PKCE required), its redirect URIs, the agent scope and the
/// MCP resource only. Safeguards: https only, no redirect, a size limit, a timeout, client_id equal to the URL, a cache.
/// </summary>
internal sealed class ClientIdMetadataDocuments(HttpClient http, AgentTokenSettings settings)
{
    private const int MaximumBytes = 5 * 1024;
    private readonly ConcurrentDictionary<string, (AgentApplication Application, DateTimeOffset Until)> cache = new(StringComparer.Ordinal);

    public static bool IsMetadataDocumentUrl(string clientId) =>
        Uri.TryCreate(clientId, UriKind.Absolute, out var url) && url.AbsolutePath.Length > 1 && url.Fragment.Length == 0
        && (url.Scheme == Uri.UriSchemeHttps || url.Scheme == Uri.UriSchemeHttp);

    public async ValueTask<AgentApplication?> ResolveAsync(string clientId, CancellationToken cancellationToken)
    {
        if (cache.TryGetValue(clientId, out var cached) && cached.Until > DateTimeOffset.UtcNow)
        {
            return cached.Application;
        }

        var url = new Uri(clientId);
        // The draft requires https; the check serves its own document over loopback http, and says so in its settings.
        if (url.Scheme != Uri.UriSchemeHttps && !(settings.AllowLoopbackHttpMetadataDocuments && url.IsLoopback))
        {
            return null;
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
        if (!response.IsSuccessStatusCode || response.Content.Headers.ContentLength > MaximumBytes)
        {
            return null;
        }

        var bytes = await response.Content.ReadAsByteArrayAsync(timeout.Token);
        if (bytes.Length > MaximumBytes)
        {
            return null;
        }

        ClientMetadata? metadata;
        try
        {
            metadata = JsonSerializer.Deserialize(bytes, ClientMetadataJson.Default.ClientMetadata);
        }
        catch (JsonException)
        {
            return null;
        }

        // The document must name itself, be a public client and declare where the codes may go.
        if (metadata is null || metadata.ClientId != clientId || metadata.RedirectUris is not { Length: > 0 }
            || metadata.TokenEndpointAuthMethod is not (null or "none"))
        {
            return null;
        }

        var application = new AgentApplication
        {
            Id = clientId,
            ClientId = clientId,
            ClientType = ClientTypes.Public,
            ApplicationType = ApplicationTypes.Native,
            // The consent is Foundry's page (space, permissions, duration), shown every time a new agent connects.
            ConsentType = ConsentTypes.Explicit,
            DisplayName = metadata.ClientName,
            RedirectUris = [.. metadata.RedirectUris],
            Permissions =
            [
                Permissions.Endpoints.Authorization,
                Permissions.Endpoints.Token,
                Permissions.GrantTypes.AuthorizationCode,
                Permissions.GrantTypes.RefreshToken,
                Permissions.ResponseTypes.Code,
                Permissions.Prefixes.Scope + settings.AgentScope,
                Permissions.Prefixes.Resource + settings.McpResource,
            ],
            Requirements = [Requirements.Features.ProofKeyForCodeExchange],
        };
        var maxAge = response.Headers.CacheControl?.MaxAge ?? TimeSpan.FromMinutes(5);
        cache[clientId] = (application, DateTimeOffset.UtcNow + (maxAge > TimeSpan.FromHours(1) ? TimeSpan.FromHours(1) : maxAge));
        return application;
    }
}

/// <summary>What the operator would configure: the MCP server's address (audience), the agent scope, the lifetimes.</summary>
internal sealed record AgentTokenSettings(string McpResource, string AgentScope, TimeSpan AccessTokenLifetime, bool AllowLoopbackHttpMetadataDocuments);

/// <summary>
/// Native clients listen on a loopback port chosen at run time: RFC 8252 (7.3) has the server accept any port there, which
/// OpenIddict's exact comparison refuses. Claude Code's own metadata document lists http://localhost/callback and
/// http://127.0.0.1/callback without a port, then listens on one. Only the port may differ, only over http on loopback.
/// </summary>
internal sealed class AgentApplicationManager(
    IOpenIddictApplicationCache<AgentApplication> cache,
    IOptionsMonitor<OpenIddictCoreOptions> options,
    IOpenIddictApplicationStore<AgentApplication> store) : OpenIddictApplicationManager<AgentApplication>(cache, NullLogger<OpenIddictApplicationManager<AgentApplication>>.Instance, options, store)
{
    public override async ValueTask<bool> ValidateRedirectUriAsync(AgentApplication application, string uri, CancellationToken cancellationToken = default)
    {
        if (await base.ValidateRedirectUriAsync(application, uri, cancellationToken))
        {
            return true;
        }

        return Uri.TryCreate(uri, UriKind.Absolute, out var requested) && IsLoopback(requested) && requested.Fragment.Length == 0
            && application.RedirectUris.Any(registered => Uri.TryCreate(registered, UriKind.Absolute, out var known) && IsLoopback(known)
                && string.Equals(known.Host, requested.Host, StringComparison.OrdinalIgnoreCase) && known.PathAndQuery == requested.PathAndQuery);
    }

    private static bool IsLoopback(Uri uri) => uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback
        && (uri.HostNameType is UriHostNameType.IPv4 or UriHostNameType.IPv6 || string.Equals(uri.Host, "localhost", StringComparison.OrdinalIgnoreCase));
}
