using System.Globalization;
using Foundry.Application.Access;
using Microsoft.AspNetCore.Authentication;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Foundry.Api.Security;

/// <summary>
/// When the identity of a person signed in to the web page was read (A6.1), the date their personal tokens rely on: the sign-in or the last
/// renewal of the session, or, without the server-side session, the day their provider issued the token of the page (<c>iat</c>).
/// With the session on, a bearer token is not the web page: it gives none. Without it, only the token of a client the instance names as that of a
/// page does (<c>FOUNDRY_OIDC_PERSON_CLIENTS</c>): any other is a program's (<c>PersonSignedIn</c>).
/// </summary>
internal static partial class IdentityReading
{
    /// <summary>The key, in the properties of the session, of the instant the identity was read.</summary>
    internal const string Item = ".foundry.identity-read-at";

    /// <summary>The time the refresh may take: past it the page goes on, and the next request tries again.</summary>
    private static readonly TimeSpan LongestRefresh = TimeSpan.FromSeconds(2);

    /// <summary>Keeps in the session that the identity was read now.</summary>
    public static void Stamp(HttpContext context, AuthenticationProperties session) =>
        session.Items[Item] = (context.RequestServices.GetService<TimeProvider>() ?? TimeProvider.System).GetUtcNow().ToString("o", CultureInfo.InvariantCulture);

    /// <summary>The instant the session keeps; none for one signed in before Foundry kept it.</summary>
    public static DateTimeOffset? In(AuthenticationProperties? session) =>
        session is not null && session.Items.TryGetValue(Item, out var read) && read is not null ? DateTimeOffset.Parse(read, CultureInfo.InvariantCulture) : null;

    /// <summary>When the identity of this request was read; none when it does not come from the web page.</summary>
    public static DateTimeOffset? Of(HttpContext? context)
    {
        if (context is null || (HasSession(context) && !IsSignedInByCookie(context)))
        {
            return null;
        }

        return In(context.Features.Get<IAuthenticateResultFeature>()?.AuthenticateResult?.Properties) ?? IssuedAt(context);
    }

    /// <summary>
    /// Once the request is signed in: what the provider last said of the person replaces what their personal tokens rely on. What cannot be
    /// kept stops no page: the next request tries again, and the tokens rely on the former reading and its date meanwhile.
    /// </summary>
    public static async Task RefreshAsync(HttpContext context, RequestDelegate next)
    {
        if (context.User.Identity?.IsAuthenticated == true && context.RequestServices.GetRequiredService<IPersonSignedIn>().Read() is { } reading)
        {
            using var bounded = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);
            bounded.CancelAfter(LongestRefresh);
            try
            {
                await context.RequestServices.GetRequiredService<RefreshPersonReadingUseCase>().HandleAsync(new RefreshPersonReadingCommand(reading.Person.Id), bounded.Token);
            }
            catch (Exception unkept) when (!context.RequestAborted.IsCancellationRequested)
            {
                LogUnkept(context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(IdentityReading)), unkept.InnerException?.Message ?? unkept.Message);
            }
        }

        await next(context);
    }

    /// <summary>The session the cookie of this request signs in; none for any other request.</summary>
    internal static AuthenticationProperties? SessionOf(HttpContext context) =>
        context.Features.Get<IAuthenticateResultFeature>()?.AuthenticateResult?.Ticket is { AuthenticationScheme: BrowserSession.CookieScheme } ticket ? ticket.Properties : null;

    private static bool HasSession(HttpContext context) =>
        context.RequestServices.GetService<BrowserSessionSettings>() is not null || context.RequestServices.GetService<GitHubSettings>() is not null;

    private static bool IsSignedInByCookie(HttpContext context) => SessionOf(context) is not null;

    private static DateTimeOffset? IssuedAt(HttpContext context) =>
        long.TryParse(context.User.FindFirst(JwtRegisteredClaimNames.Iat)?.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds)
        && seconds <= DateTimeOffset.MaxValue.ToUnixTimeSeconds() ? DateTimeOffset.FromUnixTimeSeconds(seconds) : null;

    [LoggerMessage(Level = LogLevel.Warning, Message = "What was just read of a person signed in could not be kept for their personal tokens, which rely on the former reading: {Reason}")]
    private static partial void LogUnkept(ILogger logger, string reason);
}
