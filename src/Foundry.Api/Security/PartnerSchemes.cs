using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Foundry.Api.Security;

/// <summary>
/// What the internal scheme and those of the partners share: the audience of a bearer token, whether a browser may send one, and the clients
/// whose tokens come from a page where the person acts themselves.
/// </summary>
internal sealed record BearerRules(string Audience, IReadOnlyCollection<string> HostOrigins, IReadOnlyCollection<string> PersonClients, bool SessionOn)
{
    /// <summary>
    /// The checks of a bearer token, whatever its issuer. With the browser session on, the page signs in with its session: a
    /// bearer token a browser sends is refused, unless the page that embeds the element (Microcks) sends it from its own origin.
    /// </summary>
    /// <remarks>The identity is marked as one of <paramref name="partner"/>, the company whose scheme checked it; as an internal one without.</remarks>
    /// <param name="since">The instant the issuer began to federate the company (<see cref="PartnerProvider.Since"/>): a token issued before is not of it.</param>
    public void Apply(JwtBearerOptions options, PartnerCompanyId? partner, DateTimeOffset? since = null)
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters.ValidAudience = Audience;
        options.TokenValidationParameters.RoleClaimType = FoundrySecurity.RoleClaim;
        options.TokenValidationParameters.NameClaimType = CallerName.Claim;
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                if (SessionOn && BrowserSession.IsBearerOfABrowser(context.Request, HostOrigins))
                {
                    context.Fail("A browser signs in with its session, not with a bearer token");
                }

                return Task.CompletedTask;
            },
            OnTokenValidated = context =>
            {
                if (since is { } beginning && !IsIssuedSince(context.SecurityToken, beginning))
                {
                    context.Fail("The token is of before its issuer began to federate the company");
                }

                UserAuthorizationModule.MarkPartner(context.Principal!, partner);
                UserAuthorizationModule.MarkProgram(context.Principal!, PersonClients);
                return Task.CompletedTask;
            },
        };
    }

    /// <summary>Whether the token says it was issued after that instant (<c>iat</c>), which it says to the second: one of that very second is refused.</summary>
    private static bool IsIssuedSince(SecurityToken token, DateTimeOffset beginning) =>
        token is JsonWebToken { IssuedAt: var issued } && new DateTimeOffset(DateTime.SpecifyKind(issued, DateTimeKind.Utc)).ToUnixTimeSeconds() > beginning.ToUnixTimeSeconds();
}

/// <summary>
/// The scheme that checks the bearer tokens of a partner company (FR-603): signed by the keys its own provider publishes, issued
/// by its declared issuer, for the same audience as an internal one.
/// </summary>
internal sealed class PartnerBearerOptions(PartnerProviders partners, BearerRules rules) : IConfigureNamedOptions<JwtBearerOptions>
{
    public void Configure(string? name, JwtBearerOptions options)
    {
        if (partners.Behind(PartnerSchemes.OfBearer(name)) is { } provider)
        {
            rules.Apply(options, provider.Company.Id, provider.Since);
            options.ConfigurationManager = provider.Configuration;
            options.Backchannel = provider.Channel;
        }
    }

    public void Configure(JwtBearerOptions options) => Configure(Options.DefaultName, options);
}

/// <summary>
/// The schemes of the partner companies, added while the instance runs (FR-603, Q5): one that checks the bearer tokens of a
/// company, <c>Partner:</c> and <see cref="PartnerCompanyId.Text"/>, and, when the browser session is on, one that signs its people in,
/// <c>PartnerSignIn:</c> likewise, so that a sign-in begun before a withdrawal ends in no company declared since. The options of a company welcomed or gone are read anew, never those of its former issuer.
/// </summary>
internal sealed class PartnerSchemes(
    IAuthenticationSchemeProvider schemes, IOptionsMonitorCache<JwtBearerOptions> bearers, IOptionsMonitorCache<OpenIdConnectOptions> signIns,
    BrowserSessionSettings? session = null)
{
    private const string BearerPrefix = "Partner:";
    private const string SignInPrefix = "PartnerSignIn:";

    public static string BearerOf(PartnerCompanyId company) => BearerPrefix + company.Text;

    public static string SignInOf(PartnerCompanyId company) => SignInPrefix + company.Text;

    /// <summary>The company whose bearer tokens this scheme checks; none for another scheme.</summary>
    public static PartnerCompanyId? OfBearer(string? scheme) => Of(scheme, BearerPrefix);

    /// <summary>The company whose people this scheme signs in; none for another scheme.</summary>
    public static PartnerCompanyId? OfSignIn(string? scheme) => Of(scheme, SignInPrefix);

    public void Add(PartnerCompanyId company)
    {
        Forget(company);
        schemes.TryAddScheme(new AuthenticationScheme(BearerOf(company), null, typeof(JwtBearerHandler)));
        if (session is not null)
        {
            schemes.TryAddScheme(new AuthenticationScheme(SignInOf(company), null, typeof(OpenIdConnectHandler)));
        }
    }

    public void Remove(PartnerCompanyId company)
    {
        schemes.RemoveScheme(BearerOf(company));
        schemes.RemoveScheme(SignInOf(company));
        Forget(company);
    }

    private void Forget(PartnerCompanyId company)
    {
        bearers.TryRemove(BearerOf(company));
        signIns.TryRemove(SignInOf(company));
    }

    private static PartnerCompanyId? Of(string? scheme, string prefix) =>
        scheme?.StartsWith(prefix, StringComparison.Ordinal) == true ? PartnerCompanyId.Read(scheme[prefix.Length..]) : null;
}

/// <summary>
/// The scheme that signs the people of a partner company in (FR-603): the same code flow as the internal sign-in, with the same
/// client identifier and key, at the provider of the company and coming back to an address of its own
/// (<c>/bff/partners/{company}/callback</c>), so that no answer of a provider is ever read as another one's.
/// </summary>
internal sealed class PartnerSignInOptions(PartnerProviders partners, BrowserSessionSettings session) : IConfigureNamedOptions<OpenIdConnectOptions>
{
    public void Configure(string? name, OpenIdConnectOptions options)
    {
        if (partners.Behind(PartnerSchemes.OfSignIn(name)) is not { } provider)
        {
            return;
        }

        var company = provider.Company.Id;
        BrowserSession.SignsIn(options, session);
        options.ConfigurationManager = provider.Configuration;
        options.Backchannel = provider.Channel;
        options.CallbackPath = PartnerSession.SignedInAt(company);
        options.SignedOutCallbackPath = PartnerSession.SignedOutAt(company);
        options.RemoteSignOutPath = PathString.Empty;
        var named = options.Events.OnTicketReceived;
        options.Events.OnTicketReceived = context =>
        {
            PartnerSession.Mark(context.Properties!, provider);
            return named(context);
        };
        // A refusal (the person's or the provider's) brings the person back to the address of their portal, which says so.
        options.Events.OnRemoteFailure = context =>
        {
            context.Response.Redirect(PartnerSession.RefusedAt(company));
            context.HandleResponse();
            return Task.CompletedTask;
        };
        // A provider without a sign-out of its own ends nothing: the session of Foundry alone is over.
        options.Events.OnRedirectToIdentityProviderForSignOut = context =>
        {
            if (string.IsNullOrEmpty(context.ProtocolMessage.IssuerAddress))
            {
                context.Response.Redirect(PartnerSession.PortalOf(company));
                context.HandleResponse();
            }

            return Task.CompletedTask;
        };
    }

    public void Configure(OpenIdConnectOptions options) => Configure(Options.DefaultName, options);
}
