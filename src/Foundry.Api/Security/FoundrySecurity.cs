using Foundry.Api.Shared;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Microcks;
using Foundry.Infrastructure.Security;
using Foundry.Toolkit.Settings;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Foundry.Api.Security;

/// <summary>
/// Stand-alone authentication with OIDC (PRD H12): every API call carries a bearer token of the issuer
/// <c>FOUNDRY_OIDC_AUTH_SERVER_URL</c> (its keys found by OIDC discovery) for the audience <c>FOUNDRY_OIDC_AUDIENCE</c>
/// (default <c>microcks-foundry</c>); the token's <c>groups</c> claim lists the caller's team spaces, read as roles. Without
/// an issuer, no token is valid and every API call answers 401: tests give their own identities. The web page
/// holds no token: <c>FOUNDRY_BFF_CLIENT_ID</c> turns on the server-side sign-in and its session cookie
/// (<see cref="BrowserSession"/>), or <c>FOUNDRY_BFF_PROVIDER=github</c> the sign-in with GitHub
/// (<see cref="GitHubSignIn"/>); bearer tokens stay accepted beside it, except from a browser,
/// which uses its session, unless it calls from an origin of <c>FOUNDRY_HOST_ORIGINS</c> (Microcks embedding the element).
/// A bearer token does not administer by default, whoever it names: a program may hold it, an agent among them. The clients of
/// <c>FOUNDRY_OIDC_PERSON_CLIENTS</c> are those of a page where the person acts themselves, Microcks', or of a script allowed to (PRD-access, principle 5).
/// A personal token (A6.1) is accepted beside them, by its own scheme (<see cref="PersonalTokenHandler"/>), on the routes of
/// <see cref="PersonalTokenRoutes"/> alone.
/// The probes stay open. Cross origin calls are allowed from <c>FOUNDRY_HOST_ORIGINS</c> only (the page that embeds the
/// element), without credentials, <c>Content-Disposition</c> exposed.
/// </summary>
internal static partial class FoundrySecurity
{
    /// <summary>The claim of the caller's groups: their team spaces, and the administrators' group.</summary>
    public const string RoleClaim = "groups";

    /// <summary>The policy of the « Portail partenaires » (FR-603): signed in, internal or partner; its use cases refuse anyone but a partner.</summary>
    public const string PartnerPolicy = "Partner";

    /// <summary>The claim of the issuer of an identity.</summary>
    private const string IssuerClaim = "iss";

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
        var origins = ListOf(configuration, "FOUNDRY_HOST_ORIGINS");
        var internalScheme = signsIn ? BrowserSession.Scheme : JwtBearerDefaults.AuthenticationScheme;
        var rules = new BearerRules(audience, origins, ListOf(configuration, "FOUNDRY_OIDC_PERSON_CLIENTS"), signsIn);
        var authentication = services.AddAuthentication(IssuerScheme);
        authentication.AddJwtBearer(options =>
        {
            options.Authority = issuer;
            options.RequireHttpsMetadata = issuer?.StartsWith("https:", StringComparison.OrdinalIgnoreCase) ?? true;
            rules.Apply(options, partner: null);
        });
        // FR-603: a bearer token of a partner's issuer goes to the scheme of that issuer (PartnerProviders), any other request
        // to the internal scheme, which checks it as before. A6.1: what claims to be a personal token goes to its own scheme, first.
        authentication.AddScheme<AuthenticationSchemeOptions, PersonalTokenHandler>(UserAuthorizationModule.PersonalTokens, _ => { });
        authentication.AddPolicyScheme(IssuerScheme, IssuerScheme, options => options.ForwardDefaultSelector = context =>
            PersonalTokenHandler.IsClaimedBy(context.Request) ? UserAuthorizationModule.PersonalTokens : PartnerSchemeOf(context) ?? internalScheme);
        // EP-007 (Q3): the token of the CI of an SDK repository, for the contract it is generated from and nothing else.
        authentication.AddSdkPipelines(configuration);
        // A6.5: the token of an agent, read for the front of API Foundry MCP alone.
        authentication.AddMcpAgents(configuration, issuer);
        services.AddSingleton(rules);
        services.AddSingleton<PartnerSchemes>();
        services.AddSingleton<PartnerProviders>();
        services.AddPortalAddressLimit();
        services.AddSingleton<IConfigureOptions<JwtBearerOptions>, PartnerBearerOptions>();
        // Read whatever the sign-in, so that a mistake in the setting stops the start.
        var readAsThePerson = MicrocksPersonSettings.Of(configuration);
        if (session is not null)
        {
            authentication.AddBrowserSession(issuer!, session);
            services.AddSingleton(session);
            services.AddSingleton<IConfigureOptions<OpenIdConnectOptions>, PartnerSignInOptions>();
            AddMicrocksReadAsThePerson(services, readAsThePerson);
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
            provider => provider.GetRequiredService<IHttpContextAccessor>().HttpContext?.User ?? new ClaimsPrincipal(),
            provider => provider.GetRequiredService<PartnerProviders>().Known,
            provider => RightsOf(provider.GetRequiredService<IHttpContextAccessor>().HttpContext));
        services.AddReceivedIdentity(
            provider => provider.GetRequiredService<IHttpContextAccessor>().HttpContext?.User ?? new ClaimsPrincipal(),
            github is null ? null : (github.Web, github.Organizations));
        services.AddFormerTeamSpaces(configuration,
            provider => provider.GetRequiredService<IHttpContextAccessor>().HttpContext?.User ?? new ClaimsPrincipal(),
            provider => provider.GetRequiredService<PartnerProviders>().Known,
            provider => provider.GetRequiredService<IHttpContextAccessor>().HttpContext is { } request ? RightsOfTheRequest.WholeOf(request) : InstanceRights.Undecided);
        services.AddPersonalTokensModule(configuration,
            provider => provider.GetRequiredService<IHttpContextAccessor>().HttpContext?.User ?? new ClaimsPrincipal(),
            provider => IdentityReading.Of(provider.GetRequiredService<IHttpContextAccessor>().HttpContext));
        services.AddSingleton<TokenUseRecorder>();
        services.AddSingleton<AgentCallRecorder>();
        services.AddSingleton<TokenCallIntake>();
        services.AddSingleton<RepeatableCalls>();
        services.AddSingleton<WriteLimit>();
        services.AddHostedService(provider => provider.GetRequiredService<TokenUseRecorder>());
        services.AddHostedService(provider => provider.GetRequiredService<AgentCallRecorder>());
        services.AddHostedService<AgentCallsPurge>();
        services.AddSingleton<CallerTeamSpace>();
        services.AddCors(cors => cors.AddPolicy(HostOrigins, policy => policy
            .WithOrigins(origins).AllowAnyMethod().AllowAnyHeader().WithExposedHeaders("Content-Disposition", "ETag", "RateLimit", "RateLimit-Policy", "Retry-After")));
        return services;
    }

    /// <summary>What a person reads of Microcks is read with their own token, when the instance is set so (<see cref="MicrocksPersonSettings"/>).</summary>
    private static void AddMicrocksReadAsThePerson(IServiceCollection services, MicrocksPersonSettings? settings)
    {
        if (settings is not null)
        {
            services.AddSingleton(settings);
            services.AddSingleton<MicrocksPersonToken>();
            services.AddMicrocksReadAsThePerson((provider, cancellation) =>
                provider.GetRequiredService<MicrocksPersonToken>().OfAsync(provider.GetRequiredService<IHttpContextAccessor>().HttpContext, cancellation));
        }
    }

    public static WebApplication UseFoundrySecurity(this WebApplication app)
    {
        if (UserAuthorizationModule.AllowsTestNetwork(app.Configuration))
        {
            LogTestNetwork(app.Logger);
        }

        McpAgents.RequireSettings(app.Configuration);
        app.UseCors(HostOrigins);
        app.UseRateLimiter();
        app.Use(LookForPartnersAsync);
        app.UseAuthentication();
        app.Use(KnowPartnersAsync);
        app.Use(McpAgents.BoundAsync);
        app.Use(RightsOfTheRequest.ReadAsync);
        app.Use(IdentityReading.RefreshAsync);
        app.UseAuthorization();
        // Again: a policy that names a scheme signs the request in once more, as the whole person (SdkPipelines).
        app.Use(McpAgents.BoundAsync);
        app.Use(WriteLimit.PassAsync);
        app.Use(PersonalTokenRoutes.RequireAsync);
        app.Use(ReceivedSizes.HoldAsync);
        app.Use(RepeatableCalls.PassAsync);
        if (app.Services.GetService<BrowserSessionSettings>() is not null || app.Services.GetService<GitHubSettings>() is not null)
        {
            app.MapBrowserSession();
        }

        return app;
    }

    /// <summary>
    /// Before the request is signed in (FR-603, Q5): a partner company this replica does not know yet, named by the issuer of
    /// a bearer token or by the address of its sign-in, is looked for, so that it needs no restart; not for a route that names
    /// no one (<see cref="NamesNoOne"/>).
    /// </summary>
    private static async Task LookForPartnersAsync(HttpContext context, RequestDelegate next)
    {
        if (!NamesNoOne.Is(context) && IssuerOf(context.Request) is { } issuer)
        {
            await context.RequestServices.GetRequiredService<PartnerProviders>().LookForAsync(issuer, context.RequestAborted);
        }

        if (PartnerSession.CompanyOf(context.Request.Path) is { } company)
        {
            await context.RequestServices.GetRequiredService<PartnerProviders>().FindAsync(company, context.RequestAborted);
        }

        await next(context);
    }

    /// <summary>Once the request is signed in: the rights of an identity that names its issuer are read knowing the partner companies.</summary>
    private static async Task KnowPartnersAsync(HttpContext context, RequestDelegate next)
    {
        if (context.User.HasClaim(claim => claim.Type == IssuerClaim))
        {
            await context.RequestServices.GetRequiredService<PartnerProviders>().EnsureReadAsync(context.RequestAborted);
        }

        await next(context);
    }

    /// <summary>The rights in force for this request; none decided outside a request, where the user is anonymous.</summary>
    private static InstanceRights RightsOf(HttpContext? request) => request is null ? InstanceRights.Undecided : RightsOfTheRequest.Of(request);

    /// <summary>The scheme of the partner company whose issuer the bearer token names; none for any other request.</summary>
    private static string? PartnerSchemeOf(HttpContext context) =>
        IssuerOf(context.Request) is { } named ? context.RequestServices.GetRequiredService<PartnerProviders>().BearerSchemeOf(named) : null;

    /// <summary>
    /// The issuer a bearer token names, read without checking it: it only picks the scheme, which checks the token, its
    /// signature by that issuer's keys among them; none without a bearer token or for one that cannot be read.
    /// </summary>
    private static PartnerIssuer? IssuerOf(HttpRequest request)
    {
        try
        {
            return BearerOf(request)?.Issuer is { } named ? PartnerIssuer.Read(named) : null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    /// <summary>The bearer token of a request, read without checking it: to pick a scheme and the keys to look for, and nothing else; none.</summary>
    internal static JsonWebToken? BearerOf(HttpRequest request)
    {
        var authorization = request.Headers.Authorization.ToString();
        if (!authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var token = authorization["Bearer ".Length..].Trim();
        var handler = new JsonWebTokenHandler();
        try
        {
            return handler.CanReadToken(token) ? handler.ReadJsonWebToken(token) : null;
        }
        catch (Exception unreadable) when (unreadable is ArgumentException or SecurityTokenException)
        {
            // The shape of a token and nothing in it: the internal scheme refuses it (401).
            return null;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "foundry.partner-issuers.test-network is true: the provider of a partner company may be reached by http and on a private network, never do so in production")]
    private static partial void LogTestNetwork(ILogger logger);

    /// <summary>The values of a setting that separates them by commas; none when it is missing.</summary>
    private static string[] ListOf(IConfiguration configuration, string name) =>
        Setting(configuration, name)?.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries) ?? [];

    /// <summary>A setting given empty is a missing one, as SmallRye Config reads <c>${FOUNDRY_OIDC_AUTH_SERVER_URL:}</c>.</summary>
    private static string? Setting(IConfiguration configuration, string name) =>
        configuration[name] is { Length: > 0 } value ? value.Trim() : null;
}
