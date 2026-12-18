using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Globalization;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Xml;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using OpenIddict.Server.AspNetCore;
using OpenIddict.Validation.AspNetCore;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Foundry.AotCheck.AgentTokens;

/// <summary>
/// Foundry's authorization server for agents (#694), as it would sit in Foundry.Api's process: OpenIddict's server with the
/// hand-written stores (AgentTokenStores.cs), the person's session cookie standing in for Foundry.Bff (#464), Foundry's consent
/// (space, permissions, duration), and OpenIddict's validation on a stand-in for the MCP server.
/// </summary>
internal sealed class AgentTokenServer : IAsyncDisposable
{
    public const string SessionScheme = "Foundry.Session";
    public const string SpaceClaim = "foundry_space";
    public const string PermissionsClaim = "foundry_permissions";
    private const string ConsentUntilClaim = "foundry_consent_until";
    private static readonly TimeSpan MaximumConsent = TimeSpan.FromDays(90);

    private readonly WebApplication app;

    private AgentTokenServer(WebApplication app, string issuer, AgentTokenSettings settings)
    {
        this.app = app;
        Issuer = issuer;
        Settings = settings;
    }

    public string Issuer { get; }
    public AgentTokenSettings Settings { get; }
    public IServiceProvider Services => app.Services;
    public PersonRights Rights => app.Services.GetRequiredService<PersonRights>();

    public static async Task<AgentTokenServer> StartAsync(AgentTokenSettings settings)
    {
        var port = FreePort();
        var issuer = $"http://127.0.0.1:{port}/";
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(o => o.Listen(IPAddress.Loopback, port));

        builder.Services.AddSingleton(settings);
        builder.Services.AddSingleton<PersonRights>();
        builder.Services.AddSingleton(new ClientIdMetadataDocuments(
            new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false }) { MaxResponseContentBufferSize = 64 * 1024 }, settings));

        // The person's session: in Foundry, Foundry.Bff's cookie after the identity provider's sign-in (OIDC or OAuth2).
        builder.Services.AddAuthentication(SessionScheme).AddCookie(SessionScheme, o =>
        {
            o.LoginPath = "/bff/login";
            o.Cookie.Name = "foundry-session";
            o.Cookie.HttpOnly = true;
            o.Cookie.SameSite = SameSiteMode.Lax;
        });
        builder.Services.AddAuthorization();

        var signingKey = new RsaSecurityKey(RSA.Create(2048)) { KeyId = "foundry-agents-1" };
        builder.Services.AddOpenIddict()
            .AddCore(o =>
            {
                o.SetDefaultApplicationEntity<AgentApplication>()
                    .SetDefaultAuthorizationEntity<AgentAuthorization>()
                    .SetDefaultScopeEntity<AgentScope>()
                    .SetDefaultTokenEntity<AgentToken>();
                o.ReplaceApplicationStore<AgentApplication, AgentApplicationStore>(ServiceLifetime.Singleton)
                    .ReplaceAuthorizationStore<AgentAuthorization, AgentAuthorizationStore>(ServiceLifetime.Singleton)
                    .ReplaceScopeStore<AgentScope, AgentScopeStore>(ServiceLifetime.Singleton)
                    .ReplaceTokenStore<AgentToken, AgentTokenStore>(ServiceLifetime.Singleton)
                    .ReplaceApplicationManager<AgentApplication, AgentApplicationManager>();
            })
            .AddServer(o =>
            {
                o.SetIssuer(new Uri(issuer));
                o.SetAuthorizationEndpointUris("connect/authorize").SetTokenEndpointUris("connect/token");
                // MCP clients look for RFC 8414 metadata first, then OpenID Connect discovery: both are served.
                o.SetConfigurationEndpointUris(".well-known/oauth-authorization-server", ".well-known/openid-configuration");
                o.AllowAuthorizationCodeFlow().AllowRefreshTokenFlow().RequireProofKeyForCodeExchange();
                o.Configure(options => options.CodeChallengeMethods.Remove(CodeChallengeMethods.Plain));
                o.RegisterScopes(settings.AgentScope, Scopes.OfflineAccess);
                o.RegisterResources(settings.McpResource);
                // The gateway validates by JWKS: a JWS signed RSA, not encrypted (OpenIddict encrypts access tokens by default).
                o.AddSigningKey(signingKey).DisableAccessTokenEncryption();
                // Codes and refresh tokens stay private to Foundry: encrypted with a key of its own.
                o.AddEncryptionKey(new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32)));
                o.SetAccessTokenLifetime(settings.AccessTokenLifetime);
                // A refresh token never outlives the consent, and is redeemed once: rotation with reuse detection (A6.6).
                o.DisableSlidingRefreshTokenExpiration().SetRefreshTokenReuseLeeway(TimeSpan.Zero);
                o.AddEventHandler<OpenIddictServerEvents.HandleConfigurationRequestContext>(b => b.UseInlineHandler(context =>
                {
                    // Client ID Metadata Documents: the metadata the MCP specification looks for; resolved by the application store.
                    context.Metadata["client_id_metadata_document_supported"] = true;
                    return default;
                }));
                o.UseAspNetCore()
                    .EnableAuthorizationEndpointPassthrough()
                    .EnableTokenEndpointPassthrough()
                    // Loopback http in the check only; Foundry sits behind TLS.
                    .DisableTransportSecurityRequirement();
            })
            .AddValidation(o =>
            {
                // A resource server of the agent tokens, as reShapr's gateway is: discovery, JWKS, audience = the MCP address.
                o.SetIssuer(new Uri(issuer));
                o.AddAudiences(settings.McpResource);
                o.UseSystemNetHttp();
                o.UseAspNetCore();
            });

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        MapPersonEndpoints(app);
        MapAuthorizationEndpoints(app);
        MapMetadataDocuments(app, issuer);
        app.MapGet("/mcp-stand-in", async (HttpContext http) =>
        {
            var result = await http.AuthenticateAsync(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);
            return result.Succeeded
                ? Results.Text($"{result.Principal.GetClaim(Claims.Subject)} {result.Principal.GetClaim(SpaceClaim)} {result.Principal.GetClaim(PermissionsClaim)}")
                : Results.Unauthorized();
        });

        await app.StartAsync();
        var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        Assert.That(new Uri(address).Port == port, $"Kestrel listens on {address}, not on {issuer}");
        return new AgentTokenServer(app, issuer, settings);
    }

    public async ValueTask DisposeAsync()
    {
        await app.StopAsync();
        await app.DisposeAsync();
    }

    /// <summary>Stand-ins for Foundry.Bff's sign-in (the identity provider's callback) and for the consent page of the web UI.</summary>
    private static void MapPersonEndpoints(WebApplication app)
    {
        app.MapGet("/bff/login", () => Results.Text("identity provider sign-in", statusCode: StatusCodes.Status401Unauthorized));
        app.MapGet("/bff/test-sign-in", async (HttpContext http) =>
        {
            var subject = http.Request.Query["sub"].ToString();
            var identity = new ClaimsIdentity([new Claim(Claims.Subject, subject)], SessionScheme);
            await http.SignInAsync(SessionScheme, new ClaimsPrincipal(identity));
            return Results.NoContent();
        });
        app.MapGet("/consent", async (HttpContext http) =>
        {
            // The consent page offers only what the person may grant now: the spaces where they have a role, and their permissions there.
            var session = await http.AuthenticateAsync(SessionScheme);
            var subject = session.Principal?.FindFirstValue(Claims.Subject) ?? "";
            var rights = http.RequestServices.GetRequiredService<PersonRights>();
            return Results.Text(string.Join('\n', rights.SpacesOf(subject).Select(s => $"{s.Space}: {string.Join(' ', s.Permissions.Order(StringComparer.Ordinal))}")));
        });
    }

    private static void MapAuthorizationEndpoints(WebApplication app)
    {
        app.MapMethods("/connect/authorize", [HttpMethods.Get, HttpMethods.Post], Authorize);
        app.MapPost("/connect/token", Exchange);
    }

    /// <summary>The authorization endpoint (code + PKCE): the person's session, then Foundry's consent, then the code.</summary>
    private static async Task<IResult> Authorize(HttpContext http, PersonRights rights)
    {
        var request = http.GetOpenIddictServerRequest() ?? throw new InvalidOperationException("not an OpenID Connect request");
        var session = await http.AuthenticateAsync(SessionScheme);
        if (!session.Succeeded)
        {
            return Results.Challenge(new AuthenticationProperties { RedirectUri = http.Request.Path + http.Request.QueryString }, [SessionScheme]);
        }

        if (HttpMethods.IsGet(http.Request.Method))
        {
            // Foundry's consent page posts the same request back, with the space, the permissions and the duration chosen.
            return Results.Redirect("/consent" + http.Request.QueryString);
        }

        var subject = session.Principal.FindFirstValue(Claims.Subject)!;
        var space = (string?)request["foundry_space"] ?? "";
        var chosen = ((string?)request["foundry_permissions"] ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).ToImmutableArray();
        var duration = XmlConvert.ToTimeSpan((string?)request["foundry_duration"] ?? "PT0S");
        var current = rights.Of(subject, space);
        // Never more than the person's current rights in that space (PRD-access rule 5), never longer than the maximum.
        if (chosen.IsEmpty || !chosen.All(current.Contains) || duration <= TimeSpan.Zero || duration > MaximumConsent)
        {
            return Refuse(Errors.AccessDenied, "The permissions or the duration exceed what the person may grant.");
        }

        var settings = http.RequestServices.GetRequiredService<AgentTokenSettings>();
        var identity = new ClaimsIdentity(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme, Claims.Name, Claims.Role);
        var until = DateTimeOffset.UtcNow + duration;
        identity.SetClaim(Claims.Subject, subject)
            .SetClaim(SpaceClaim, space)
            .SetClaim(PermissionsClaim, string.Join(' ', chosen))
            .SetClaim(ConsentUntilClaim, until.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture));
        // offline_access is Foundry's to grant: an agent renews its short token by rotation (A6.6) whether its client asked or not.
        identity.SetScopes(request.GetScopes().Intersect([settings.AgentScope]).Append(Scopes.OfflineAccess));
        identity.SetResources(request.GetResources());
        identity.SetRefreshTokenLifetime(duration);
        identity.SetAccessTokenLifetime(Shortest(settings.AccessTokenLifetime, duration));
        identity.SetDestinations(Destinations);

        // The authorization is the connected agent (A6.10): revoking it revokes its tokens.
        var applications = http.RequestServices.GetRequiredService<IOpenIddictApplicationManager>();
        var authorizations = http.RequestServices.GetRequiredService<IOpenIddictAuthorizationManager>();
        var application = await applications.FindByClientIdAsync(request.ClientId!, http.RequestAborted) ?? throw new InvalidOperationException("unknown client");
        var authorization = await authorizations.CreateAsync(identity, subject, (await applications.GetIdAsync(application, http.RequestAborted))!,
            AuthorizationTypes.Permanent, identity.GetScopes(), http.RequestAborted);
        identity.SetAuthorizationId(await authorizations.GetIdAsync(authorization, http.RequestAborted));
        return Results.SignIn(new ClaimsPrincipal(identity), properties: null, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    /// <summary>
    /// The token endpoint: OpenIddict has checked the code (PKCE, client, redirect) or the refresh token (rotation, authorization
    /// still valid); Foundry narrows the permissions to the person's current rights and never goes past the consent.
    /// </summary>
    private static async Task<IResult> Exchange(HttpContext http, PersonRights rights)
    {
        var result = await http.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        if (!result.Succeeded)
        {
            return Refuse(Errors.InvalidGrant, "The grant is no longer valid.");
        }

        var identity = new ClaimsIdentity(result.Principal.Claims, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme, Claims.Name, Claims.Role);
        var subject = identity.GetClaim(Claims.Subject)!;
        var current = rights.Of(subject, identity.GetClaim(SpaceClaim) ?? "");
        var kept = (identity.GetClaim(PermissionsClaim) ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(current.Contains).ToArray();
        var remaining = DateTimeOffset.FromUnixTimeSeconds(long.Parse(identity.GetClaim(ConsentUntilClaim)!, CultureInfo.InvariantCulture)) - DateTimeOffset.UtcNow;
        if (kept.Length == 0 || remaining <= TimeSpan.Zero)
        {
            return Refuse(Errors.InvalidGrant, "The person no longer has these rights, or the consent ended.");
        }

        identity.SetClaim(PermissionsClaim, string.Join(' ', kept));
        identity.SetAccessTokenLifetime(Shortest(http.RequestServices.GetRequiredService<AgentTokenSettings>().AccessTokenLifetime, remaining));
        identity.SetDestinations(Destinations);
        return Results.SignIn(new ClaimsPrincipal(identity), properties: null, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    /// <summary>
    /// The documents MCP clients publish at their client_id (served here for the check): one shaped as Claude Code's own
    /// (https://claude.ai/oauth/claude-code-client-metadata: redirect URIs without a port), and an impostor naming another client.
    /// </summary>
    private static void MapMetadataDocuments(WebApplication app, string issuer)
    {
        app.MapGet("/clients/agent.json", () => Results.Text(
            $$"""{"client_id":"{{issuer}}clients/agent.json","client_name":"Agent of the check","redirect_uris":["http://localhost/callback","http://127.0.0.1/callback"],"grant_types":["authorization_code","refresh_token"],"response_types":["code"],"application_type":"native","token_endpoint_auth_method":"none"}""",
            "application/json"));
        app.MapGet("/clients/impostor.json", () => Results.Text(
            $$"""{"client_id":"{{issuer}}clients/agent.json","client_name":"Impostor","redirect_uris":["http://localhost/callback"],"token_endpoint_auth_method":"none"}""",
            "application/json"));
    }

    private static IEnumerable<string> Destinations(Claim claim) => claim.Type switch
    {
        // Into the access token: who, where, what. The consent's end stays in the code and the refresh token, private to Foundry.
        Claims.Subject or SpaceClaim or PermissionsClaim => [OpenIddictConstants.Destinations.AccessToken],
        _ => [],
    };

    private static TimeSpan Shortest(TimeSpan a, TimeSpan b) => a < b ? a : b;

    private static IResult Refuse(string error, string description) => Results.Forbid(
        new AuthenticationProperties(new Dictionary<string, string?>
        {
            [OpenIddictServerAspNetCoreConstants.Properties.Error] = error,
            [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = description,
        }),
        [OpenIddictServerAspNetCoreDefaults.AuthenticationScheme]);

    private static int FreePort()
    {
        using var listener = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}

/// <summary>The person's current rights per space: in Foundry, their roles (A2), read at every grant and every refresh.</summary>
internal sealed class PersonRights
{
    private readonly ConcurrentDictionary<(string Subject, string Space), ImmutableHashSet<string>> rights = new();

    public void Grant(string subject, string space, params string[] permissions) => rights[(subject, space)] = [.. permissions];

    public ImmutableHashSet<string> Of(string subject, string space) => rights.GetValueOrDefault((subject, space)) ?? [];

    public IEnumerable<(string Space, ImmutableHashSet<string> Permissions)> SpacesOf(string subject) =>
        rights.Where(r => r.Key.Subject == subject).Select(r => (r.Key.Space, r.Value));
}
