using System.Globalization;
using System.Security.Claims;
using Foundry.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace Foundry.Api.Security;

/// <summary>
/// Keeps the web page's session in step with the provider's (PRD-access A1.6): when the access token is about to expire,
/// the server renews it with the refresh token, the client signed in with its key, and reads the identity again from the
/// new ID token, so a group taken away applies at the next renewal at the latest. A renewal the provider refuses (its
/// session ended, the person disabled) ends the session in Foundry too: the request answers 401. A provider that does not
/// answer for now ends nothing: the request answers 503 (<see cref="IdentityProviderUnavailableException"/>) and the next one asks
/// again. The provider is the one the session was signed in at, that of the instance or that of a partner company.
/// </summary>
internal static class SessionRenewal
{
    /// <summary>How long before the access token expires the session renews it.</summary>
    private static readonly TimeSpan Ahead = TimeSpan.FromSeconds(30);

    /// <summary>
    /// How long an access token is held to live, in seconds, whatever its provider says: long enough for a provider not to be
    /// asked at each request, short enough for what it takes away to apply within the hour; five minutes when it does not say
    /// (<c>expires_in</c> is only recommended, RFC 6749).
    /// </summary>
    private const int ShortestLifetime = 60;
    private const int LongestLifetime = 3600;
    private const int UnsaidLifetime = 300;

    private static readonly JsonWebTokenHandler IdTokens = new();

    /// <summary>Ends a session of a partner company that is no longer one (<see cref="PartnerSession"/>), then renews the session when it is due.</summary>
    public static async Task KeepInStepAsync(CookieValidatePrincipalContext context, BrowserSessionSettings settings)
    {
        if (await PartnerSession.HoldsAsync(context))
        {
            await RenewWhenDueAsync(context, settings);
        }
        else
        {
            await EndAsync(context);
        }
    }

    private static async Task RenewWhenDueAsync(CookieValidatePrincipalContext context, BrowserSessionSettings settings)
    {
        var now = (context.HttpContext.RequestServices.GetService<TimeProvider>() ?? TimeProvider.System).GetUtcNow();
        var refreshToken = context.Properties.GetTokenValue("refresh_token");
        if (refreshToken is null || !IsDue(context.Properties.GetTokenValue("expires_at"), now))
        {
            return;
        }

        var cancellationToken = context.HttpContext.RequestAborted;
        var oidc = context.HttpContext.RequestServices.GetRequiredService<IOptionsMonitor<OpenIdConnectOptions>>().Get(PartnerSession.SignInSchemeOf(context.Properties));
        var provider = await IdentityProviderExchange.AskAsync(() => oidc.ConfigurationManager!.GetConfigurationAsync(cancellationToken), cancellationToken);
        var request = new OpenIdConnectMessage
        {
            GrantType = OpenIdConnectGrantTypes.RefreshToken,
            RefreshToken = refreshToken,
            ClientId = settings.ClientId,
        };
        BrowserSession.SignAs(settings, request, provider.Issuer);
        using var form = new FormUrlEncodedContent(request.Parameters);
        var renewed = await IdentityProviderExchange.AskAsync(() => RenewedAsync(oidc.Backchannel, provider.TokenEndpoint, form, cancellationToken), cancellationToken);
        var identity = renewed?.IdToken is { } idToken ? await IdentityOfAsync(idToken, provider, settings) : null;
        if (identity is null)
        {
            await EndAsync(context);
            return;
        }

        var person = new ClaimsPrincipal(identity);
        UserAuthorizationModule.MarkPartner(person, PartnerSession.CompanyOf(context.Properties));
        context.ReplacePrincipal(person);
        context.Properties.StoreTokens(
        [
            new AuthenticationToken { Name = "access_token", Value = renewed!.AccessToken },
            new AuthenticationToken { Name = "refresh_token", Value = renewed.RefreshToken ?? refreshToken },
            new AuthenticationToken { Name = "id_token", Value = renewed.IdToken },
            new AuthenticationToken { Name = "token_type", Value = renewed.TokenType },
            new AuthenticationToken
            {
                Name = "expires_at",
                Value = now.AddSeconds(LifetimeOf(renewed.ExpiresIn)).ToString("o", CultureInfo.InvariantCulture),
            },
        ]);
        IdentityReading.Stamp(context.HttpContext, context.Properties);
        context.ShouldRenew = true;
    }

    /// <summary>The tokens the provider gives for this refresh token; none when it refuses it.</summary>
    private static async Task<OpenIdConnectMessage?> RenewedAsync(HttpClient provider, string tokenEndpoint, HttpContent form, CancellationToken cancellationToken)
    {
        using var response = await IdentityProviderExchange.DecidedAsync(await provider.PostAsync(new Uri(tokenEndpoint), form, cancellationToken), cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        try
        {
            return new OpenIdConnectMessage(await response.Content.ReadAsStringAsync(cancellationToken));
        }
        catch (ArgumentException notJson)
        {
            throw new IdentityProviderUnavailableException(notJson);
        }
    }

    private static Task EndAsync(CookieValidatePrincipalContext context)
    {
        context.RejectPrincipal();
        return context.HttpContext.SignOutAsync(BrowserSession.CookieScheme);
    }

    /// <summary>The seconds an access token is held to live, given what its provider announces (<c>expires_in</c>).</summary>
    public static int LifetimeOf(string? expiresIn) =>
        int.TryParse(expiresIn, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds) ? Math.Clamp(seconds, ShortestLifetime, LongestLifetime) : UnsaidLifetime;

    private static bool IsDue(string? expiresAt, DateTimeOffset now) =>
        expiresAt is null || DateTimeOffset.Parse(expiresAt, CultureInfo.InvariantCulture) - now <= Ahead;

    /// <summary>The identity of the renewed ID token, checked as the sign-in checks it; none when it does not hold.</summary>
    private static async Task<ClaimsIdentity?> IdentityOfAsync(string idToken, OpenIdConnectConfiguration provider, BrowserSessionSettings settings)
    {
        var checkedToken = await IdTokens.ValidateTokenAsync(idToken, new TokenValidationParameters
        {
            ValidIssuer = provider.Issuer,
            ValidAudience = settings.ClientId,
            IssuerSigningKeys = provider.SigningKeys,
            NameClaimType = CallerName.Claim,
            RoleClaimType = FoundrySecurity.RoleClaim,
            AuthenticationType = BrowserSession.SignInScheme,
        });
        return checkedToken.IsValid ? checkedToken.ClaimsIdentity : null;
    }
}
