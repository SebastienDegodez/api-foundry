using Foundry.Api.Shared;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace Foundry.Api.Security;

/// <summary>
/// The routes of the web page's session (PRD-access A1.5, A3.5), mapped only when the browser session is on
/// (<see cref="BrowserSession"/>). <c>GET /bff/login?returnUrl=</c> starts the sign-in at the identity provider and comes
/// back to <c>returnUrl</c>, a local path only (400 otherwise). <c>GET /bff/user</c> answers who is signed in, the same
/// shape whatever the provider, 401 without a session (never a redirection). <c>POST /bff/logout?sid=</c>, a form post
/// that names the session <c>/bff/user</c> gave, ends it in Foundry and at the provider; without a session it goes home.
/// <c>GET /bff/partners/{company}/login</c> starts the sign-in at the provider of a partner company (<see cref="PartnerSession"/>).
/// <c>POST /bff/backchannel-logout</c> ends, at the provider's word, a session it ended (<see cref="BackChannelLogout"/>).
/// </summary>
internal static class BrowserSessionEndpoints
{
    private const string SignOutPath = "/bff/logout";

    /// <summary>Only the cookie signs in <c>/bff/user</c>: a bearer token has no session.</summary>
    private static readonly AuthorizationPolicy SignedInByCookie =
        new AuthorizationPolicyBuilder(BrowserSession.CookieScheme).RequireAuthenticatedUser().Build();

    public static WebApplication MapBrowserSession(this WebApplication app)
    {
        var bff = app.MapGroup("/bff");
        // GitHub has no OpenID Connect session: signing out ends Foundry's only, and no back channel ends it.
        var github = app.Services.GetService<GitHubSettings>() is not null;
        var provider = github ? GitHubSignIn.Kind : "oidc";
        bff.MapGet("/login", (string? returnUrl) => Results.Challenge(
            new AuthenticationProperties { RedirectUri = LocalPathOf(returnUrl, "/") }, [BrowserSession.SignInScheme])).AllowAnonymous();
        bff.MapGet("/user", async (HttpContext context) =>
        {
            var session = await context.AuthenticateAsync(BrowserSession.CookieScheme);
            return SignedInPerson.Of(session.Principal!, session.Properties!, provider);
        }).RequireAuthorization(SignedInByCookie);
        bff.MapPost("/logout", async (string? sid, HttpContext context) =>
        {
            var session = await context.AuthenticateAsync(BrowserSession.CookieScheme);
            if (!session.Succeeded)
            {
                return Results.Redirect("/");
            }

            if (sid is null || sid != session.Properties.Items[BrowserSession.SessionItem])
            {
                throw new MalformedRequestException("sid");
            }

            var isKnownHere = !github && PartnerSession.IsProviderKnown(session.Properties, context.RequestServices.GetRequiredService<PartnerProviders>());
            string[] signedOutOf = isKnownHere ? await SignedOutOfAsync(context, PartnerSession.SignInSchemeOf(session.Properties)) : [BrowserSession.CookieScheme];
            var home = PartnerSession.CompanyOf(session.Properties) is { } company ? PartnerSession.PortalOf(company) : "/";
            return Results.SignOut(new AuthenticationProperties { RedirectUri = home }, signedOutOf);
        }).AllowAnonymous();
        if (!github)
        {
            bff.MapGet("/partners/{company}/login", PartnerSession.SignInAsync).AllowAnonymous();
            bff.MapPost("/backchannel-logout", BackChannelLogout.EndAsync).AllowAnonymous().DisableAntiforgery();
        }

        return app;
    }

    /// <summary>
    /// Foundry and the provider of <paramref name="scheme"/>; Foundry alone when that provider cannot be read for now or
    /// has no sign-out of its own, so that a person leaves whatever its state.
    /// </summary>
    private static async Task<string[]> SignedOutOfAsync(HttpContext context, string scheme)
    {
        var provider = context.RequestServices.GetRequiredService<IOptionsMonitor<OpenIdConnectOptions>>().Get(scheme);
        try
        {
            var known = await IdentityProviderExchange.AskAsync(() => provider.ConfigurationManager!.GetConfigurationAsync(context.RequestAborted), context.RequestAborted);
            return string.IsNullOrEmpty(known.EndSessionEndpoint) ? [BrowserSession.CookieScheme] : [BrowserSession.CookieScheme, scheme];
        }
        catch (IdentityProviderUnavailableException)
        {
            return [BrowserSession.CookieScheme];
        }
    }

    /// <summary>The sign-out, which names its session rather than carrying <c>X-CSRF</c>: a form post cannot add a header.</summary>
    public static bool IsSignOut(HttpRequest request) =>
        HttpMethods.IsPost(request.Method) && request.Path.Equals(SignOutPath, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The page to come back to: a path of this host, <paramref name="home"/> when none is given; an address of another host, or one a
    /// browser reads as such (<c>//host</c>, <c>/\host</c>), is refused; so is any character but the visible ones of ASCII, as an
    /// address is written: a browser drops the tabs and the line ends before it reads it, and a header carries no other one.
    /// </summary>
    public static string LocalPathOf(string? returnUrl, string home) => returnUrl switch
    {
        null or "" => home,
        _ when returnUrl.Any(character => character is < '!' or > '~') => throw new MalformedRequestException("returnUrl"),
        ['/', '/' or '\\', ..] => throw new MalformedRequestException("returnUrl"),
        ['/', ..] => returnUrl,
        _ => throw new MalformedRequestException("returnUrl"),
    };
}

/// <summary>
/// Who is signed in on the web page: the stable identifier the provider gives, the name, the e-mail, the groups, the
/// provider kind, when the session ends without a request, and the address that ends it. Never a token.
/// </summary>
internal sealed record SignedInPerson(
    string Id, string? Name, string? Email, IReadOnlyList<string> Groups, string Provider, DateTimeOffset? SessionExpiresAt, string LogoutUrl)
{
    public static SignedInPerson Of(System.Security.Claims.ClaimsPrincipal person, AuthenticationProperties session, string provider) => new(
        person.FindFirst("sub")?.Value ?? string.Empty,
        person.FindFirst("name")?.Value ?? person.FindFirst(CallerName.Claim)?.Value,
        person.FindFirst("email")?.Value,
        [.. person.FindAll(FoundrySecurity.RoleClaim).Select(group => group.Value)],
        provider,
        session.ExpiresUtc,
        $"/bff/logout?sid={session.Items[BrowserSession.SessionItem]}");
}
