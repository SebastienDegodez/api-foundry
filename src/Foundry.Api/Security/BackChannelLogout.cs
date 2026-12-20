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
/// logout event and the provider's <c>sid</c>, and no nonce; otherwise 400. A session Foundry does not keep is no error.
/// </summary>
internal static class BackChannelLogout
{
    public const string Path = "/bff/backchannel-logout";

    private const string LogoutEvent = "http://schemas.openid.net/event/backchannel-logout";

    public static async Task<IResult> EndAsync(HttpContext context, BrowserSessionTickets sessions, IOptionsMonitor<OpenIdConnectOptions> clients)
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
        if (!validated.IsValid || validated.SecurityToken is not JsonWebToken token || !IsLogout(token)
            || !token.TryGetPayloadValue<string>(BrowserSessionTickets.ProviderSessionClaim, out var providerSession))
        {
            return Results.BadRequest();
        }

        await sessions.EndProviderSessionAsync(providerSession, cancellation);
        return Results.Ok();
    }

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
