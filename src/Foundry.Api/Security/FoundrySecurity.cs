using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Foundry.Infrastructure.Security;
using Foundry.Infrastructure.Settings;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;

namespace Foundry.Api.Security;

/// <summary>
/// Stand-alone authentication with OIDC (PRD H12): every API call carries a bearer token of the issuer
/// <c>FOUNDRY_OIDC_AUTH_SERVER_URL</c> (its keys found by OIDC discovery) for the audience <c>FOUNDRY_OIDC_AUDIENCE</c>
/// (default <c>microcks-foundry</c>); the token's <c>groups</c> claim lists the caller's team spaces, read as roles. Without
/// an issuer, no token is valid and every API call answers 401: tests give their own identities. The web page signs in
/// itself (Authorization Code with PKCE) and sends the bearer token, unless <c>FOUNDRY_BFF_CLIENT_ID</c> turns on the
/// server-side sign-in and its session cookie (<see cref="BrowserSession"/>), or <c>FOUNDRY_BFF_PROVIDER=github</c> the
/// sign-in with GitHub (<see cref="GitHubSignIn"/>); bearer tokens stay accepted beside it, except from a browser,
/// which uses its session, unless it calls from an origin of <c>FOUNDRY_HOST_ORIGINS</c> (Microcks embedding the element).
/// The probes stay open. Cross origin calls are allowed from <c>FOUNDRY_HOST_ORIGINS</c> only (the page that embeds the
/// element), without credentials, <c>Content-Disposition</c> exposed.
/// </summary>
internal static class FoundrySecurity
{
    /// <summary>The claim of the caller's groups: their team spaces, and the administrators' group.</summary>
    public const string RoleClaim = "groups";

    /// <summary>The policy of the « Portail partenaires » (FR-603): signed in, internal or partner; its use cases refuse anyone but a partner.</summary>
    public const string PartnerPolicy = "Partner";

    private const string StandardAudience = "microcks-foundry";
    private const string HostOrigins = "FoundryHostOrigins";

    /// <summary>The scheme that sends a bearer token of a partner's federated issuer to that issuer's scheme, any other request to the internal one.</summary>
    private const string IssuerScheme = "FoundryIssuer";

    public static IServiceCollection AddFoundrySecurity(this IServiceCollection services, IConfiguration configuration)
    {
        var issuer = Setting(configuration, "FOUNDRY_OIDC_AUTH_SERVER_URL");
        var audience = Setting(configuration, "FOUNDRY_OIDC_AUDIENCE") ?? StandardAudience;
        var github = GitHubSignIn.SettingsOf(name => Setting(configuration, name));
        var session = github is null ? BrowserSession.SettingsOf(name => Setting(configuration, name), issuer) : null;
        var signsIn = session is not null || github is not null;
        var origins = Setting(configuration, "FOUNDRY_HOST_ORIGINS")?.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries) ?? [];
        var internalScheme = signsIn ? BrowserSession.Scheme : JwtBearerDefaults.AuthenticationScheme;
        // EP-006-S01 (FR-603): the federated issuer of each partner company seeded, distinct from the internal one.
        var partners = UserAuthorizationModule.PartnerIssuersOf(configuration);
        var authentication = services.AddAuthentication(partners.Count > 0 ? IssuerScheme : internalScheme);
        authentication.AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            options.Authority = issuer;
            options.RequireHttpsMetadata = issuer?.StartsWith("https:", StringComparison.OrdinalIgnoreCase) ?? true;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidAudience = audience,
                RoleClaimType = RoleClaim,
                NameClaimType = CallerName.Claim,
            };
            if (signsIn)
            {
                // The page signs in with its session: a bearer token a browser sends is refused, unless the page that
                // embeds the element (Microcks) sends it from its own origin.
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        if (BrowserSession.IsBearerOfABrowser(context.Request, origins))
                        {
                            context.Fail("A browser signs in with its session, not with a bearer token");
                        }

                        return Task.CompletedTask;
                    },
                };
            }
        });
        AddPartnerIssuers(authentication, partners, audience, internalScheme);
        if (session is not null)
        {
            authentication.AddBrowserSession(issuer!, session);
            services.AddSingleton(session);
        }

        if (github is not null)
        {
            authentication.AddGitHubSignIn(github);
            services.AddSingleton(github);
        }

        if (signsIn)
        {
            services.AddBrowserSessionModule(configuration);
            // The cookie names the session; the session itself stays in the storage every replica shares.
            services.TryAddSingleton(TimeProvider.System);
            services.AddSingleton<BrowserSessionTickets>();
            services.AddOptions<CookieAuthenticationOptions>(BrowserSession.CookieScheme)
                .Configure<BrowserSessionTickets>((options, tickets) => options.SessionStore = tickets);
        }

        // Closed by default, everything but the probes: a route mapped outside /api is never anonymous by mistake. Every route
        // but the « Portail partenaires » is for internal people: a partner's identity is refused there, whatever its groups
        // (FR-603, NFR-07), the use cases refusing it too.
        var internalOnly = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().AddRequirements(new InternalUserRequirement()).Build();
        services.AddAuthorization(options =>
        {
            options.DefaultPolicy = internalOnly;
            options.FallbackPolicy = internalOnly;
            options.AddPolicy(PartnerPolicy, policy => policy.RequireAuthenticatedUser());
        });
        services.AddSingleton<IAuthorizationHandler, InternalUserHandler>();
        // The user's rights: one reading of the identity, shared by the route filters and the use cases.
        services.AddHttpContextAccessor();
        services.AddUserAuthorizationModule(configuration,
            provider => provider.GetRequiredService<IHttpContextAccessor>().HttpContext?.User ?? new ClaimsPrincipal());
        services.AddSingleton<CallerTeamSpace>();
        services.AddCors(cors => cors.AddPolicy(HostOrigins, policy => policy
            .WithOrigins(origins).AllowAnyMethod().AllowAnyHeader().WithExposedHeaders("Content-Disposition")));
        return services;
    }

    public static WebApplication UseFoundrySecurity(this WebApplication app)
    {
        app.UseCors(HostOrigins);
        app.UseAuthentication();
        app.UseAuthorization();
        if (app.Services.GetService<BrowserSessionSettings>() is not null || app.Services.GetService<GitHubSettings>() is not null)
        {
            app.MapBrowserSession();
        }

        return app;
    }

    /// <summary>
    /// A bearer scheme per federated issuer of a partner company (FR-603), its keys found by OIDC discovery, for the same
    /// audience as the internal issuer, and the scheme that picks it by the issuer a bearer token names: a token of no partner
    /// issuer, or a request without one, goes to <paramref name="internalScheme"/>, which checks it as before.
    /// </summary>
    private static void AddPartnerIssuers(AuthenticationBuilder authentication, IReadOnlyList<string> partners, string audience, string internalScheme)
    {
        if (partners.Count == 0)
        {
            return;
        }

        var schemes = partners.Select((partner, index) => (Issuer: partner, Scheme: "Partner" + index.ToString(System.Globalization.CultureInfo.InvariantCulture))).ToList();
        foreach (var (partner, scheme) in schemes)
        {
            authentication.AddJwtBearer(scheme, options =>
            {
                options.MapInboundClaims = false;
                options.Authority = partner;
                options.RequireHttpsMetadata = partner.StartsWith("https:", StringComparison.OrdinalIgnoreCase);
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidAudience = audience,
                    RoleClaimType = RoleClaim,
                    NameClaimType = CallerName.Claim,
                };
            });
        }

        authentication.AddPolicyScheme(IssuerScheme, IssuerScheme, options => options.ForwardDefaultSelector = context =>
            IssuerOf(context.Request) is { } named && schemes.FirstOrDefault(known => known.Issuer == named) is { Scheme: not null } chosen
                ? chosen.Scheme
                : internalScheme);
    }

    /// <summary>
    /// The issuer a bearer token names, read without checking it: it only picks the scheme, which checks the token, its
    /// signature by that issuer's keys among them; none without a bearer token or for one that cannot be read.
    /// </summary>
    private static string? IssuerOf(HttpRequest request)
    {
        var authorization = request.Headers.Authorization.ToString();
        if (!authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var token = authorization["Bearer ".Length..].Trim();
        var handler = new Microsoft.IdentityModel.JsonWebTokens.JsonWebTokenHandler();
        return handler.CanReadToken(token) ? handler.ReadJsonWebToken(token).Issuer.TrimEnd('/') : null;
    }

    /// <summary>A setting given empty is a missing one, as SmallRye Config reads <c>${FOUNDRY_OIDC_AUTH_SERVER_URL:}</c>.</summary>
    private static string? Setting(IConfiguration configuration, string name) =>
        configuration[name] is { Length: > 0 } value ? value.Trim() : null;
}
