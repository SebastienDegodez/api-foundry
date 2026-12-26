using System.Text.Encodings.Web;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Extensions.Options;

namespace Foundry.Api.Security;

/// <summary>
/// The scheme that checks the personal tokens (A6.1): <c>Authorization: Bearer foundry_pat_…</c>. Whatever claims to be one comes here and
/// nowhere else, so that a bad token is refused (401), never read as another identity nor as no one. A token nobody created, badly
/// written, sent by a browser or without a role left has one answer; a revoked, an expired or a sleeping one says so to its bearer, as does
/// any while the administrators closed them (403, A6.2) and one that calls too often (429, NFR-A04). The token goes no further than its fingerprint: it is in no claim, no message and no log.
/// </summary>
internal sealed class PersonalTokenHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logs, UrlEncoder encoder, TokenCallIntake intake, IEnumerable<IExceptionHandler> refusals)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logs, encoder)
{
    private const string Bearer = "Bearer ";

    /// <summary>Whether this request claims to carry a personal token, well written or not.</summary>
    public static bool IsClaimedBy(HttpRequest request) => TextOf(request) is { } text && PersonalTokenText.IsClaimedBy(text);

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (Context.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() is not null || !IsClaimedBy(Request))
        {
            return AuthenticateResult.NoResult();
        }

        try
        {
            var bearer = await intake.TakeAsync(Context, FingerprintOf(Request));
            return AuthenticateResult.Success(new AuthenticationTicket(UserAuthorizationModule.PersonOf(bearer, CallerName.Claim), Scheme.Name));
        }
        catch (Exception refused) when (refused is PersonalTokenRefusedException or PersonalTokenRevokedException or PersonalTokenExpiredException or PersonalTokensClosedException or PersonalTokenAsleepException or TooManyTokenCallsException)
        {
            return AuthenticateResult.Fail(refused);
        }
    }

    protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        var failure = (await HandleAuthenticateOnceSafeAsync()).Failure ?? new PersonalTokenRefusedException();
        foreach (var refusal in refusals)
        {
            if (await refusal.TryHandleAsync(Context, failure, Context.RequestAborted))
            {
                return;
            }
        }
    }

    /// <summary>The fingerprint of the token; one a browser sends is refused, as a page signs in with its session: a token has no place there.</summary>
    private static TokenFingerprint FingerprintOf(HttpRequest request) =>
        !BrowserSession.IsBearerOfABrowser(request, []) && PersonalTokenText.Read(TextOf(request)) is { } token ? token.Fingerprint() : throw new PersonalTokenRefusedException();

    private static string? TextOf(HttpRequest request) =>
        request.Headers.Authorization.ToString() is var header && header.StartsWith(Bearer, StringComparison.OrdinalIgnoreCase) ? header[Bearer.Length..].Trim() : null;
}
