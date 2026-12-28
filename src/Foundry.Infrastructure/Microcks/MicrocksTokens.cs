using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Foundry.Application.Design.Published;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// The tokens of Microcks' realm Foundry asks for with its read-only client (<see cref="MicrocksServiceAccount"/>): its own, with the
/// client-credentials grant, and that of a person, with the assertion another realm gave of them (RFC 7523).
/// </summary>
internal static class MicrocksTokens
{
    private const string AssertionGrant = "urn:ietf:params:oauth:grant-type:jwt-bearer";

    /// <summary>How long a token lives, in seconds, when the realm does not say.</summary>
    private const long UnsaidLifetime = 60;

    /// <summary>Beyond about 31 years a lifetime is as good as forever: clamped, so that no date overflows.</summary>
    private const long LongestLifetime = 1_000_000_000;

    /// <summary>The service account's own token.</summary>
    public static Task<(string Token, TimeSpan Lifetime)> OwnAsync(MicrocksServiceAccount account, TimeSpan timeout, CancellationToken cancellation) =>
        AskAsync(account, "grant_type=client_credentials", timeout, isRefusal: _ => false, cancellation);

    /// <summary>The token of the person this assertion names; a request the realm refuses is the person refused.</summary>
    public static Task<(string Token, TimeSpan Lifetime)> RedeemedAsync(MicrocksServiceAccount account, string assertion, TimeSpan timeout, CancellationToken cancellation) =>
        AskAsync(account, $"grant_type={Uri.EscapeDataString(AssertionGrant)}&assertion={Uri.EscapeDataString(assertion)}", timeout, IsRefused, cancellation);

    private static bool IsRefused(HttpStatusCode status) => status is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden;

    private static async Task<(string Token, TimeSpan Lifetime)> AskAsync(
        MicrocksServiceAccount account, string form, TimeSpan timeout, Func<HttpStatusCode, bool> isRefusal, CancellationToken cancellation)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, account.TokenEndpoint)
        {
            Content = new StringContent(form, Encoding.UTF8),
        };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/x-www-form-urlencoded");
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(account.ClientId + ":" + account.ClientSecret)));
        var answer = (await MicrocksExchange.SendAsync(request, timeout, isAbsent: _ => false, isRefusal, cancellation).ConfigureAwait(false))!;
        return answer.Path("access_token").AsText() is { Length: > 0 } token ? (token, LifetimeOf(answer)) : throw new MicrocksUnavailableException();
    }

    private static TimeSpan LifetimeOf(JsonTree answer) =>
        TimeSpan.FromSeconds(Math.Clamp(answer.Path("expires_in").AsLong(UnsaidLifetime), -LongestLifetime, LongestLifetime));
}
