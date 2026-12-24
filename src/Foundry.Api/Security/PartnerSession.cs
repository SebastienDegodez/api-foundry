using System.Globalization;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Foundry.Api.Security;

/// <summary>
/// The browser session of a person of a partner company (FR-603): signed in at the provider of their company, « Se connecter
/// avec Lumen Bank », without any account or password in Foundry. The session keeps which company it is of: renewed and ended at
/// that company's provider, and over as soon as the platform no longer knows the company or its issuer is another one, never
/// read as an internal session.
/// </summary>
internal static partial class PartnerSession
{
    /// <summary>The key of the company in the session's properties; an internal session has none.</summary>
    private const string CompanyItem = ".foundry.partner";

    /// <summary>The key of the instant the issuer it was signed in at began to federate the company; absent for one that never changed.</summary>
    private const string SinceItem = ".foundry.partner.since";

    private const string Routes = "/bff/partners";

    /// <summary>The steps a provider sends the people of a company back to, once signed in and once signed out.</summary>
    private const string SignedInStep = "callback";
    private const string SignedOutStep = "signed-out";

    /// <summary>The address of the page of a company's portal.</summary>
    public static string PortalOf(PartnerCompanyId company) => "/#portal/" + company.Value;

    /// <summary>The page of a company's portal, told that the sign-in did not complete.</summary>
    public static string RefusedAt(PartnerCompanyId company) => "/?login_error=access_denied#portal/" + company.Value;

    /// <summary>The address that starts the sign-in at the provider of a company.</summary>
    public static string SignInAt(string company) => $"{Routes}/{company}/login";

    /// <summary>The address the provider of a company sends its people back to, once signed in.</summary>
    public static PathString SignedInAt(PartnerCompanyId company) => $"{Routes}/{company.Value}/{SignedInStep}";

    /// <summary>The address the provider of a company sends its people back to, once signed out.</summary>
    public static PathString SignedOutAt(PartnerCompanyId company) => $"{Routes}/{company.Value}/{SignedOutStep}";

    /// <summary>Whether this path is one a provider sends people back to, <c>/bff/partners/{company}/callback</c> or <c>/signed-out</c>.</summary>
    public static bool IsWayBack(PathString path) =>
        path.StartsWithSegments(Routes, StringComparison.OrdinalIgnoreCase, out var rest) && rest.Value?.Split('/') is [_, _, var step]
        && (step.Equals(SignedInStep, StringComparison.OrdinalIgnoreCase) || step.Equals(SignedOutStep, StringComparison.OrdinalIgnoreCase));

    /// <summary>The company the path of a sign-in names, <c>/bff/partners/{company}/…</c>; none for any other path.</summary>
    public static string? CompanyOf(PathString path) =>
        path.StartsWithSegments(Routes, StringComparison.OrdinalIgnoreCase, out var rest) && rest.Value?.Split('/') is [_, var company, ..] ? company : null;

    /// <summary>Marks the session as one of this company, signed in at this provider.</summary>
    public static void Mark(AuthenticationProperties session, PartnerProvider provider)
    {
        session.Items[CompanyItem] = provider.Company.Id.Text;
        session.SetString(SinceItem, SinceOf(provider));
    }

    /// <summary>The company a session is of; none for an internal one.</summary>
    public static PartnerCompanyId? CompanyOf(AuthenticationProperties session) =>
        session.Items.TryGetValue(CompanyItem, out var company) && company is not null
            ? PartnerCompanyId.Read(company) ?? throw new ArgumentException(PartnerCompanyId.NotAPartnerCompany, nameof(session)) : null;

    /// <summary>The scheme whose provider this session was signed in at, which renews and ends it.</summary>
    public static string SignInSchemeOf(AuthenticationProperties session) =>
        CompanyOf(session) is { } company ? PartnerSchemes.SignInOf(company) : BrowserSession.SignInScheme;

    /// <summary>Whether this replica knows the provider the session was signed in at: not that of a company, before it could read them once.</summary>
    public static bool IsProviderKnown(AuthenticationProperties session, PartnerProviders partners) =>
        CompanyOf(session) is not { } company || partners.Behind(company) is not null;

    /// <summary>
    /// Whether the session is an internal one, or of a company the platform still federates by the issuer it was signed in at, in
    /// the same partnership: one declared again after its withdrawal takes up no session of before, nor does an issuer left then
    /// put back. A platform that cannot tell, its storage failing, fails the request and ends no session.
    /// </summary>
    public static async Task<bool> HoldsAsync(CookieValidatePrincipalContext context)
    {
        var signedInAs = CompanyOf(context.Properties);
        if (signedInAs != UserAuthorizationModule.MarkedPartner(context.Principal))
        {
            return false;
        }

        if (signedInAs is not { } company)
        {
            return true;
        }

        var provider = await context.HttpContext.RequestServices.GetRequiredService<PartnerProviders>().OfSessionAsync(company, context.HttpContext.RequestAborted);
        return provider?.Company.Id == company && PartnerIssuer.Read(context.Principal?.FindFirst("iss")?.Value) == provider.Company.Issuer
            && context.Properties.GetString(SinceItem) == SinceOf(provider);
    }

    /// <summary>
    /// <c>GET /bff/partners/{company}/login?returnUrl=</c>: starts the sign-in at the provider of the company and comes back to
    /// <c>returnUrl</c>, the portal of the company by default. A company that does not exist answers <c>PageNotFound</c> (404); a
    /// provider that does not answer brings the person back to the portal, which says that the sign-in did not complete.
    /// </summary>
    public static async Task<IResult> SignInAsync(string company, string? returnUrl, PartnerProviders partners, ILoggerFactory logs, CancellationToken cancellationToken)
    {
        // Already looked for on the way in, as the address names it (FoundrySecurity).
        var provider = partners.Of(company) ?? throw new PartnerPageNotFoundException();
        var known = provider.Company.Id;
        var back = BrowserSessionEndpoints.LocalPathOf(returnUrl, PortalOf(known));
        try
        {
            await provider.Configuration.GetConfigurationAsync(cancellationToken);
        }
        catch (InvalidOperationException unavailable)
        {
            LogUnavailable(logs.CreateLogger(typeof(PartnerSession)), known.Value, unavailable);
            return Results.Redirect(RefusedAt(known));
        }

        return Results.Challenge(new AuthenticationProperties { RedirectUri = back }, [PartnerSchemes.SignInOf(known)]);
    }

    private static string? SinceOf(PartnerProvider provider) => provider.Since?.UtcTicks.ToString(CultureInfo.InvariantCulture);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The identity provider of the partner company {Company} cannot be used")]
    private static partial void LogUnavailable(ILogger logger, string company, Exception failure);
}
