using System.Globalization;
using System.Security.Cryptography;
using Foundry.Application.Catalogue;
using Foundry.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace Foundry.Api.Security;

/// <summary>
/// The sign-in of the stand-alone web page on the server (PRD-access A1.5): the code flow with PKCE runs in Foundry, the
/// client authenticated by <c>private_key_jwt</c> (RFC 7523), and the browser keeps only an <c>HttpOnly</c> session cookie;
/// the tokens stay on the server. On when <c>FOUNDRY_BFF_CLIENT_ID</c> is set, beside the bearer tokens of the CLI, the
/// agents and the element Microcks embeds: a request that carries <c>Authorization: Bearer</c> is read by the bearer
/// scheme, any other by the cookie. A request the cookie signs in must carry <c>X-CSRF: 1</c>, which a page of another
/// origin cannot send; the sign-out is a form post that names the session instead.
/// </summary>
internal static class BrowserSession
{
    /// <summary>The scheme that picks, request by request, the bearer token or the session cookie.</summary>
    public const string Scheme = "Foundry";

    /// <summary>The session cookie of the web page.</summary>
    public const string CookieScheme = "FoundrySession";

    /// <summary>The sign-in at the identity provider, code flow with PKCE.</summary>
    public const string SignInScheme = "FoundrySignIn";

    /// <summary>The header a request signed in by the cookie carries, <c>1</c>.</summary>
    public const string CsrfHeader = "X-CSRF";

    /// <summary>The key of the session's identifier in the cookie's properties, which the sign-out names.</summary>
    public const string SessionItem = ".foundry.session";

    private const string CookieName = "__Host-foundry";
    private const string ClientAssertionType = "urn:ietf:params:oauth:client-assertion-type:jwt-bearer";

    /// <summary>The longest a session lives without a request; since the sign-in, for one its provider cannot renew.</summary>
    internal static readonly TimeSpan IdleSession = TimeSpan.FromHours(8);

    /// <summary>The settings of the browser session, none when <c>FOUNDRY_BFF_CLIENT_ID</c> is not set.</summary>
    public static BrowserSessionSettings? SettingsOf(Func<string, string?> setting, string? issuer)
    {
        var client = setting("FOUNDRY_BFF_CLIENT_ID");
        if (client is null)
        {
            return null;
        }

        if (issuer is null)
        {
            throw new ArgumentException("FOUNDRY_BFF_CLIENT_ID: the sign-in of the web page needs FOUNDRY_OIDC_AUTH_SERVER_URL", nameof(setting));
        }

        var file = setting("FOUNDRY_BFF_CLIENT_KEY_FILE")
            ?? throw new ArgumentException("FOUNDRY_BFF_CLIENT_KEY_FILE: the private key the web page's client signs in with is missing", nameof(setting));
        return new BrowserSessionSettings(client, ClientKey.Read(file));
    }

    /// <summary>Adds the choice of the scheme, the session cookie and the sign-in at <paramref name="issuer"/>.</summary>
    public static AuthenticationBuilder AddBrowserSession(this AuthenticationBuilder authentication, string issuer, BrowserSessionSettings settings)
    {
        authentication.AddSessionCookie(context => SessionRenewal.KeepInStepAsync(context, settings));
        authentication.AddOpenIdConnect(SignInScheme, options =>
        {
            SignsIn(options, settings);
            options.Authority = issuer;
            options.RequireHttpsMetadata = issuer.StartsWith("https:", StringComparison.OrdinalIgnoreCase);
            options.CallbackPath = "/bff/callback";
            options.SignedOutCallbackPath = "/bff/signed-out";
        });
        return authentication;
    }

    /// <summary>
    /// The sign-in of the web page at an OpenID Connect provider, that of the instance or that of a partner company
    /// (<see cref="PartnerSignInOptions"/>): the code flow with PKCE, the client signed in with its key, the session cookie.
    /// </summary>
    public static void SignsIn(OpenIdConnectOptions options, BrowserSessionSettings settings)
    {
        options.SignInScheme = CookieScheme;
        options.ClientId = settings.ClientId;
        options.ResponseType = OpenIdConnectResponseType.Code;
        options.UsePkce = true;
        options.SaveTokens = true;
        options.BackchannelTimeout = IdentityProviderExchange.Patience;
        options.MapInboundClaims = false;
        options.Scope.Add("email");
        // The session keeps who issued the identity, which tells a partner's from an internal one (FR-603).
        options.ClaimActions.Remove(JwtRegisteredClaimNames.Iss);
        options.TokenValidationParameters.NameClaimType = CallerName.Claim;
        options.TokenValidationParameters.RoleClaimType = FoundrySecurity.RoleClaim;
        // The client signs in with its key at both calls the flow makes to the provider: the pushed authorization
        // request (RFC 9126, used when the provider offers it) and the exchange of the code. The audience is the
        // issuer the provider announces, which may differ from the address Foundry reaches it at (a provider behind
        // another host name for the browser).
        options.Events.OnPushAuthorization = async context =>
            SignAs(settings, context.ProtocolMessage, await AnnouncedIssuerAsync(context.Options, context.HttpContext.RequestAborted));
        options.Events.OnAuthorizationCodeReceived = async context =>
            SignAs(settings, context.TokenEndpointRequest!, await AnnouncedIssuerAsync(context.Options, context.HttpContext.RequestAborted));
        // The first access token is held to live as long as the next ones (SessionRenewal).
        options.Events.OnTokenResponseReceived = context =>
        {
            context.TokenEndpointResponse.ExpiresIn = SessionRenewal.LifetimeOf(context.TokenEndpointResponse.ExpiresIn).ToString(CultureInfo.InvariantCulture);
            return Task.CompletedTask;
        };
        options.Events.OnTicketReceived = context =>
        {
            UserAuthorizationModule.MarkPartner(context.Principal!, PartnerSession.CompanyOf(context.Properties!));
            // Without a refresh token the provider is never asked again: the session ends at a fixed hour, however used.
            context.Properties!.AllowRefresh = context.Properties.GetTokenValue("refresh_token") is null ? false : null;
            context.Properties.Items[SessionItem] = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
            IdentityReading.Stamp(context.HttpContext, context.Properties);
            return Task.CompletedTask;
        };
    }

    /// <summary>
    /// A request a browser sent (it always adds <c>Sec-Fetch-*</c> or <c>Origin</c>, which a page cannot remove), from no
    /// origin of <paramref name="hostOrigins"/>: with the session on, such a request may not use a bearer token, so that a
    /// token a page kept or was given never stands in for the session. The CLI and the agents send none of these headers.
    /// </summary>
    public static bool IsBearerOfABrowser(HttpRequest request, IReadOnlyCollection<string> hostOrigins)
    {
        var origin = request.Headers.Origin.ToString();
        var fromBrowser = origin.Length > 0 || request.Headers.ContainsKey("Sec-Fetch-Site") || request.Headers.ContainsKey("Sec-Fetch-Mode");
        return fromBrowser && !hostOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Adds the choice of the scheme (a bearer token, or the session cookie) and the session cookie, whatever the
    /// provider; <paramref name="renew"/> keeps the session in step with the provider's.
    /// </summary>
    public static AuthenticationBuilder AddSessionCookie(this AuthenticationBuilder authentication, Func<CookieValidatePrincipalContext, Task> renew)
    {
        authentication.AddPolicyScheme(Scheme, Scheme, options => options.ForwardDefaultSelector = context =>
            context.Request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                ? JwtBearerDefaults.AuthenticationScheme
                : CookieScheme);
        authentication.AddCookie(CookieScheme, options =>
        {
            options.Cookie.Name = CookieName;
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.Path = "/";
            options.ExpireTimeSpan = IdleSession;
            options.SlidingExpiration = true;
            // An API answers 401 and 403, never a redirection: the page decides when to sign in.
            options.Events.OnRedirectToLogin = Answer(StatusCodes.Status401Unauthorized);
            options.Events.OnRedirectToAccessDenied = Answer(StatusCodes.Status403Forbidden);
            options.Events.OnValidatePrincipal = context => ValidateAsync(context, renew);
        });
        return authentication;
    }

    /// <summary>The issuer of the provider's discovery document, read through the handler's own cache.</summary>
    private static async Task<string> AnnouncedIssuerAsync(OpenIdConnectOptions options, CancellationToken cancellation)
    {
        var configuration = await options.ConfigurationManager!.GetConfigurationAsync(cancellation);
        return configuration.Issuer;
    }

    /// <summary>The client's assertion for the provider, whose issuer is its audience (RFC 7523).</summary>
    public static void SignAs(BrowserSessionSettings settings, OpenIdConnectMessage request, string issuer)
    {
        request.ClientAssertionType = ClientAssertionType;
        request.ClientAssertion = settings.Key.Assertion(settings.ClientId, issuer);
    }

    /// <summary>
    /// A session cookie alone signs nothing in: a page of another origin sends it but cannot add <c>X-CSRF</c>. The
    /// sign-out, a form post, names the session instead (<see cref="BrowserSessionEndpoints"/>). A session the cookie
    /// signs in is then kept in step with the provider's by <paramref name="renew"/> (<see cref="SessionRenewal"/>,
    /// <see cref="GitHubSignIn"/>).
    /// </summary>
    private static async Task ValidateAsync(CookieValidatePrincipalContext context, Func<CookieValidatePrincipalContext, Task> renew)
    {
        if (!BrowserSessionEndpoints.IsSignOut(context.Request) && context.Request.Headers[CsrfHeader] != "1")
        {
            context.RejectPrincipal();
            return;
        }

        try
        {
            await renew(context);
        }
        catch (Exception unavailable) when (unavailable is IdentityProviderUnavailableException or PartnerCompaniesUnavailableException && BrowserSessionEndpoints.IsSignOut(context.Request))
        {
            // Whoever leaves needs no fresh identity: the session ends in Foundry, whether its provider answers or not, and
            // whether the companies can be read or not.
        }
        catch (PartnerCompaniesUnavailableException) when (NamesNoOne.Is(context.HttpContext))
        {
            // The answer is the same for anyone: this request is signed in as no one, and the session stays.
            context.RejectPrincipal();
        }
    }

    private static Func<RedirectContext<CookieAuthenticationOptions>, Task> Answer(int status) => context =>
    {
        context.Response.StatusCode = status;
        return Task.CompletedTask;
    };
}

/// <summary>The client of the web page at the identity provider: its identifier and the key it signs in with.</summary>
internal sealed record BrowserSessionSettings(string ClientId, ClientKey Key);

/// <summary>
/// The private key of the web page's client (<c>private_key_jwt</c>, RFC 7523): it signs a short assertion at each call
/// to the token endpoint. Its identifier is its JWK thumbprint (RFC 7638), the <c>kid</c> the identity provider matches.
/// </summary>
internal sealed class ClientKey
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(1);
    private static readonly JsonWebTokenHandler Tokens = new();

    private readonly SigningCredentials credentials;

    private ClientKey(RsaSecurityKey key)
    {
        key.KeyId = Base64UrlEncoder.Encode(JsonWebKeyConverter.ConvertFromRSASecurityKey(key).ComputeJwkThumbprint());
        credentials = new SigningCredentials(key, SecurityAlgorithms.RsaSha256);
    }

    /// <summary>The key of a PEM file, RSA; refused, naming the setting, when the file cannot be read or holds no RSA key.</summary>
    public static ClientKey Read(string file)
    {
        var rsa = RSA.Create();
        try
        {
            rsa.ImportFromPem(File.ReadAllText(file));
        }
        catch (Exception refused) when (refused is IOException or UnauthorizedAccessException or ArgumentException or CryptographicException)
        {
            rsa.Dispose();
            throw new ArgumentException($"FOUNDRY_BFF_CLIENT_KEY_FILE: {file} holds no RSA private key", nameof(file), refused);
        }

        return new ClientKey(new RsaSecurityKey(rsa));
    }

    /// <summary>The key, already loaded: a test gives the one it registered at the identity provider.</summary>
    public static ClientKey Of(RSA rsa) => new(new RsaSecurityKey(rsa));

    /// <summary>The identifier of the key, its JWK thumbprint.</summary>
    public string Id => credentials.Key.KeyId;

    /// <summary>The assertion of <paramref name="client"/> for <paramref name="audience"/>, valid one minute, used once.</summary>
    public string Assertion(string client, string audience)
    {
        var now = DateTime.UtcNow;
        return Tokens.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = client,
            Audience = audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = now + Lifetime,
            Claims = new Dictionary<string, object>
            {
                [JwtRegisteredClaimNames.Sub] = client,
                [JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString("N"),
            },
            SigningCredentials = credentials,
        });
    }
}
