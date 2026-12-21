using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Options;

namespace Foundry.Api.Security;

/// <summary>What the internal scheme and those of the partners share: the audience of a bearer token, and whether a browser may send one.</summary>
internal sealed record BearerRules(string Audience, IReadOnlyCollection<string> HostOrigins, bool SessionOn)
{
    /// <summary>
    /// The checks of a bearer token, whatever its issuer. With the browser session on, the page signs in with its session: a
    /// bearer token a browser sends is refused, unless the page that embeds the element (Microcks) sends it from its own origin.
    /// </summary>
    public void Apply(JwtBearerOptions options)
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters.ValidAudience = Audience;
        options.TokenValidationParameters.RoleClaimType = FoundrySecurity.RoleClaim;
        options.TokenValidationParameters.NameClaimType = CallerName.Claim;
        if (SessionOn)
        {
            options.Events = new JwtBearerEvents
            {
                OnMessageReceived = context =>
                {
                    if (BrowserSession.IsBearerOfABrowser(context.Request, HostOrigins))
                    {
                        context.Fail("A browser signs in with its session, not with a bearer token");
                    }

                    return Task.CompletedTask;
                },
            };
        }
    }
}

/// <summary>
/// The scheme that checks the bearer tokens of a partner company (FR-603): signed by the keys its own provider publishes, issued
/// by its declared issuer, for the same audience as an internal one.
/// </summary>
internal sealed class PartnerBearerOptions(PartnerProviders partners, BearerRules rules) : IConfigureNamedOptions<JwtBearerOptions>
{
    public void Configure(string? name, JwtBearerOptions options)
    {
        if (partners.OfBearerScheme(name) is { } provider)
        {
            rules.Apply(options);
            options.ConfigurationManager = provider.Configuration;
            options.Backchannel = provider.Channel;
        }
    }

    public void Configure(JwtBearerOptions options) => Configure(Options.DefaultName, options);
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
        if (partners.OfSignInScheme(name) is not { } provider)
        {
            return;
        }

        var company = provider.Company.Id;
        BrowserSession.SignsIn(options, session);
        options.ConfigurationManager = provider.Configuration;
        options.Backchannel = provider.Channel;
        options.CallbackPath = PartnerSession.PathOf(company, "callback");
        options.SignedOutCallbackPath = PartnerSession.PathOf(company, "signed-out");
        options.RemoteSignOutPath = PathString.Empty;
        var named = options.Events.OnTicketReceived;
        options.Events.OnTicketReceived = context =>
        {
            PartnerSession.Mark(context.Properties!, company);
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
