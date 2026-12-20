using System.Security.Claims;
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

    private const string StandardAudience = "microcks-foundry";
    private const string HostOrigins = "FoundryHostOrigins";

    public static IServiceCollection AddFoundrySecurity(this IServiceCollection services, IConfiguration configuration)
    {
        var issuer = Setting(configuration, "FOUNDRY_OIDC_AUTH_SERVER_URL");
        var audience = Setting(configuration, "FOUNDRY_OIDC_AUDIENCE") ?? StandardAudience;
        var github = GitHubSignIn.SettingsOf(name => Setting(configuration, name));
        var session = github is null ? BrowserSession.SettingsOf(name => Setting(configuration, name), issuer) : null;
        var signsIn = session is not null || github is not null;
        var origins = Setting(configuration, "FOUNDRY_HOST_ORIGINS")?.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries) ?? [];
        var authentication = services.AddAuthentication(signsIn ? BrowserSession.Scheme : JwtBearerDefaults.AuthenticationScheme);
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

        // Closed by default, everything but the probes: a route mapped outside /api is never anonymous by mistake.
        services.AddAuthorization(options => options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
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

    /// <summary>A setting given empty is a missing one, as SmallRye Config reads <c>${FOUNDRY_OIDC_AUTH_SERVER_URL:}</c>.</summary>
    private static string? Setting(IConfiguration configuration, string name) =>
        configuration[name] is { Length: > 0 } value ? value.Trim() : null;
}
