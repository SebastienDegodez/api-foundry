using System.Globalization;
using Foundry.Application.Design.Published;
using Foundry.Infrastructure.Microcks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Foundry.Api.Security;

/// <summary>
/// The token a person signed in to the web page reads Microcks with (PRD-access A1.5): asked for at their first read, kept in their
/// session on the server until shortly before it expires, and gone with it. The token of their session never goes to Microcks.
/// None for anyone the exchange is not possible for: a bearer token (the CLI, a personal token, the page inside Microcks), a partner company,
/// no request at all. A provider that refuses is <see cref="MicrocksAccessRefusedException"/>, one that does not answer
/// <see cref="MicrocksUnavailableException"/>: the service account never reads in their place.
/// </summary>
internal sealed partial class MicrocksPersonToken(
    MicrocksPersonSettings settings, BrowserSessionSettings client, IOptionsMonitor<OpenIdConnectOptions> providers, BrowserSessionTickets tickets, IConfiguration configuration,
    ILogger<MicrocksPersonToken> logger)
{
    private const string ExchangeGrant = "urn:ietf:params:oauth:grant-type:token-exchange";
    private const string AccessTokenType = "urn:ietf:params:oauth:token-type:access_token";

    /// <summary>How long before it expires a token is no longer kept; half its life when it lives less than twice that.</summary>
    private static readonly TimeSpan Ahead = TimeSpan.FromSeconds(30);

    /// <summary>The token of the person of <paramref name="request"/>, the same for all its reads; none when the service account reads.</summary>
    public async Task<string?> OfAsync(HttpContext? request, CancellationToken cancellation)
    {
        if (request is null || IdentityReading.SessionOf(request) is not { } session || PartnerSession.CompanyOf(session) is not null)
        {
            return null;
        }

        Task<string> asked;
        lock (request.Items)
        {
            asked = request.Items.TryGetValue(typeof(MicrocksPersonToken), out var started) ? (Task<string>)started! : KeptOrNewAsync(session, request.RequestAborted);
            request.Items[typeof(MicrocksPersonToken)] = asked;
        }

        return await asked.WaitAsync(cancellation);
    }

    private async Task<string> KeptOrNewAsync(AuthenticationProperties session, CancellationToken cancellation)
    {
        if (await tickets.MicrocksTokenOfAsync(session, cancellation) is { } kept)
        {
            return kept;
        }

        var (token, lifetime) = await NewAsync(session.GetTokenValue("access_token"), cancellation);
        await tickets.KeepMicrocksTokenAsync(session, token, lifetime - (lifetime / 2 < Ahead ? lifetime / 2 : Ahead));
        return token;
    }

    private async Task<(string Token, TimeSpan Lifetime)> NewAsync(string? signedIn, CancellationToken cancellation)
    {
        try
        {
            var exchanged = await ExchangedAsync(signedIn ?? throw new MicrocksAccessRefusedException(), cancellation) ?? throw new MicrocksAccessRefusedException();
            if (string.IsNullOrEmpty(exchanged.AccessToken))
            {
                throw new MicrocksUnavailableException();
            }

            return settings.HasItsOwnRealm
                ? await MicrocksPersonModule.RedeemAsync(configuration, exchanged.AccessToken, cancellation)
                : (exchanged.AccessToken, TimeSpan.FromSeconds(int.TryParse(exchanged.ExpiresIn, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds) ? seconds : 0));
        }
        catch (MicrocksAccessRefusedException)
        {
            LogRefused(logger, settings.Audience);
            throw;
        }
        catch (IdentityProviderUnavailableException unanswered)
        {
            throw new MicrocksUnavailableException(unanswered);
        }
    }

    /// <summary>What the provider of the instance gives for the token of the session (RFC 8693); none when it refuses.</summary>
    private async Task<OpenIdConnectMessage?> ExchangedAsync(string signedIn, CancellationToken cancellation)
    {
        var oidc = providers.Get(BrowserSession.SignInScheme);
        var provider = await IdentityProviderExchange.AskAsync(() => oidc.ConfigurationManager!.GetConfigurationAsync(cancellation), cancellation);
        var request = new OpenIdConnectMessage { GrantType = ExchangeGrant, ClientId = client.ClientId };
        request.SetParameter("subject_token", signedIn);
        request.SetParameter("subject_token_type", AccessTokenType);
        request.SetParameter("requested_token_type", AccessTokenType);
        request.SetParameter("audience", settings.Audience);
        BrowserSession.SignAs(client, request, provider.Issuer);
        return await IdentityProviderExchange.TokensAsync(oidc.Backchannel, provider.TokenEndpoint, request, cancellation);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The identity provider refused the token a person reads Microcks with, for the audience {Audience}: its own journal says why")]
    private static partial void LogRefused(ILogger logger, string audience);
}
