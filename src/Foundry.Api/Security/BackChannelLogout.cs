using System.Text.Json;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Foundry.Api.Security;

/// <summary>
/// <c>POST /bff/backchannel-logout</c> (OpenID Connect Back-Channel Logout 1.0): the identity provider says, server to server,
/// that a person's session ended there; Foundry removes at once the browser session it signed in with it, rather than at
/// its next renewal. The logout token must be signed by the provider, for the web page's client, carry the back-channel
/// logout event and the provider's <c>sid</c>, no nonce, a recent <c>iat</c> and a <c>jti</c> never seen; otherwise 400.
/// A session Foundry does not keep is no error.
/// </summary>
internal static class BackChannelLogout
{
    public const string Path = "/bff/backchannel-logout";

    /// <summary>The name of the event, as the specification writes it: an identifier, never an address Foundry calls.</summary>
    private const string LogoutEvent = "http://schemas.openid.net/event/backchannel-logout"; // NOSONAR: an identifier, not a request

    /// <summary>How old a logout token may be, and how long its <c>jti</c> is remembered against a replay.</summary>
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(2);

    public static async Task<IResult> EndAsync(
        HttpContext context, BrowserSessionTickets sessions, IOptionsMonitor<OpenIdConnectOptions> clients, TimeProvider clock)
    {
        var cancellation = context.RequestAborted;
        var form = await context.Request.ReadFormAsync(cancellation);
        var client = clients.Get(BrowserSession.SignInScheme);
        var provider = await client.ConfigurationManager!.GetConfigurationAsync(cancellation);
        var validated = await new JsonWebTokenHandler().ValidateTokenAsync(form["logout_token"].ToString(), new TokenValidationParameters
        {
            ValidIssuer = provider.Issuer,
            ValidAudience = client.ClientId,
            IssuerSigningKeys = provider.SigningKeys,
            RequireExpirationTime = false,
        });
        var now = clock.GetUtcNow();
        if (!validated.IsValid || validated.SecurityToken is not JsonWebToken token || !IsLogout(token) || !IsRecent(token, now)
            || !token.TryGetPayloadValue<string>(BrowserSessionTickets.ProviderSessionClaim, out var providerSession)
            || string.IsNullOrEmpty(token.Id) || !await sessions.TakeLogoutTokenAsync(token.Id, now + Window, cancellation))
        {
            return Results.BadRequest();
        }

        await sessions.EndProviderSessionAsync(providerSession, cancellation);
        return Results.Ok();
    }

    /// <summary>Issued within <see cref="Window"/> of now, either way: an older token, or one from the future, is refused.</summary>
    private static bool IsRecent(JsonWebToken token, DateTimeOffset now) =>
        token.IssuedAt != DateTime.MinValue && (now - new DateTimeOffset(token.IssuedAt, TimeSpan.Zero)).Duration() <= Window;

    /// <summary>A logout token: the back-channel logout event among its events, and no nonce (an ID token is never one).</summary>
    private static bool IsLogout(JsonWebToken token)
    {
        if (token.TryGetPayloadValue<string>("nonce", out _) || !token.TryGetClaim("events", out var events))
        {
            return false;
        }

        try
        {
            using var parsed = JsonDocument.Parse(events.Value);
            return parsed.RootElement.ValueKind == JsonValueKind.Object && parsed.RootElement.TryGetProperty(LogoutEvent, out _);
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
