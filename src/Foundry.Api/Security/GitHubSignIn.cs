using System.Globalization;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.Extensions.Options;

namespace Foundry.Api.Security;

/// <summary>
/// The sign-in of the web page with GitHub, github.com or GitHub Enterprise Server (PRD-access A1.1, A1.2, A1.6): on when
/// <c>FOUNDRY_BFF_PROVIDER</c> is <c>github</c>. Foundry is an OAuth client of GitHub (an OAuth app or a GitHub App), code
/// flow with PKCE, its secret read from <c>FOUNDRY_BFF_CLIENT_SECRET_FILE</c>. The identity is GitHub's numeric id (never
/// the login, which can change), the name, the primary verified e-mail, and as groups the teams
/// <c>organisation/team</c> of the organisations <c>FOUNDRY_BFF_GITHUB_ORGANIZATIONS</c> admits; a person in none of them
/// is not signed in. GitHub gives no ID token: Foundry reads the identity again every five minutes with the access token,
/// and a token GitHub revoked, or a person who left the admitted organisations, ends the session. The sign-out ends the
/// session in Foundry only.
/// </summary>
internal static partial class GitHubSignIn
{
    public const string Provider = "github";

    /// <summary>The provider kind <c>/bff/user</c> names: an OAuth 2.0 provider without OpenID Connect.</summary>
    public const string Kind = "oauth2";

    /// <summary>How long the identity read from GitHub holds before it is read again.</summary>
    internal static readonly TimeSpan Reading = TimeSpan.FromMinutes(5);

    private const string ReadAtItem = ".foundry.identity-read-at";
    private const string PublicGitHub = "https://github.com/";

    /// <summary>The settings of the sign-in with GitHub, none when <c>FOUNDRY_BFF_PROVIDER</c> is not <c>github</c>.</summary>
    public static GitHubSettings? SettingsOf(Func<string, string?> setting)
    {
        if (!string.Equals(setting("FOUNDRY_BFF_PROVIDER"), Provider, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var client = setting("FOUNDRY_BFF_CLIENT_ID")
            ?? throw new ArgumentException("FOUNDRY_BFF_CLIENT_ID: the sign-in with GitHub needs the client id of Foundry's OAuth app or GitHub App", nameof(setting));
        var secret = SecretOf(setting("FOUNDRY_BFF_CLIENT_SECRET_FILE"));
        var organisations = setting("FOUNDRY_BFF_GITHUB_ORGANIZATIONS")?.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries) ?? [];
        if (organisations.Length == 0)
        {
            throw new ArgumentException("FOUNDRY_BFF_GITHUB_ORGANIZATIONS: name the GitHub organisations whose members may sign in", nameof(setting));
        }

        var web = new Uri((setting("FOUNDRY_BFF_GITHUB_URL") ?? PublicGitHub).TrimEnd('/') + "/");
        var api = web.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase) ? new Uri("https://api.github.com/") : new Uri(web, "api/v3/");
        return new GitHubSettings(
            client, secret, new Uri(web, "login/oauth/authorize").ToString(), new Uri(web, "login/oauth/access_token").ToString(), api,
            new HashSet<string>(organisations, StringComparer.OrdinalIgnoreCase));
    }

    /// <summary>Adds the sign-in at GitHub, which signs the session cookie in.</summary>
    public static AuthenticationBuilder AddGitHubSignIn(this AuthenticationBuilder authentication, GitHubSettings settings) =>
        authentication.AddSessionCookie(context => ReadAgainWhenDueAsync(context, settings)).AddOAuth(BrowserSession.SignInScheme, options =>
        {
            options.SignInScheme = BrowserSession.CookieScheme;
            options.ClientId = settings.ClientId;
            options.ClientSecret = settings.Secret;
            options.AuthorizationEndpoint = settings.AuthorizationEndpoint;
            options.TokenEndpoint = settings.TokenEndpoint;
            options.CallbackPath = "/bff/callback";
            options.UsePkce = true;
            options.SaveTokens = true;
            options.BackchannelTimeout = IdentityProviderExchange.Patience;
            options.Scope.Add("read:user");
            options.Scope.Add("user:email");
            options.Scope.Add("read:org");
            options.Events.OnCreatingTicket = async context =>
            {
                var identity = await IdentityOfAsync(context.Backchannel, context.AccessToken!, settings, context.HttpContext.RequestAborted)
                    ?? throw new AuthenticationFailureException("access_denied: the person belongs to none of the admitted GitHub organisations");
                context.Principal = new ClaimsPrincipal(identity);
                context.Properties.Items[BrowserSession.SessionItem] = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
                context.Properties.Items[ReadAtItem] = ClockOf(context.HttpContext).GetUtcNow().ToString("o", CultureInfo.InvariantCulture);
            };
            // A refusal (the person's, GitHub's or Foundry's) brings the person back to the page, which says so.
            options.Events.OnRemoteFailure = context =>
            {
                NotCompleted(context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(GitHubSignIn)),
                    context.Failure?.Message);
                context.Response.Redirect("/?login_error=access_denied");
                context.HandleResponse();
                return Task.CompletedTask;
            };
        });

    /// <summary>
    /// Reads the identity again when it is older than <see cref="Reading"/>; ends the session when GitHub refuses, keeps it when
    /// GitHub does not answer for now (<see cref="IdentityProviderUnavailableException"/>).
    /// </summary>
    public static async Task ReadAgainWhenDueAsync(CookieValidatePrincipalContext context, GitHubSettings settings)
    {
        var now = ClockOf(context.HttpContext).GetUtcNow();
        var readAt = context.Properties.Items.TryGetValue(ReadAtItem, out var read) && read is not null
            ? DateTimeOffset.Parse(read, CultureInfo.InvariantCulture)
            : DateTimeOffset.MinValue;
        if (now - readAt < Reading)
        {
            return;
        }

        var options = context.HttpContext.RequestServices.GetRequiredService<IOptionsMonitor<OAuthOptions>>().Get(BrowserSession.SignInScheme);
        var accessToken = context.Properties.GetTokenValue("access_token");
        var identity = accessToken is null ? null : await IdentityProviderExchange.AskAsync(
            () => IdentityOfAsync(options.Backchannel, accessToken, settings, context.HttpContext.RequestAborted), context.HttpContext.RequestAborted);
        if (identity is null)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(BrowserSession.CookieScheme);
            return;
        }

        context.ReplacePrincipal(new ClaimsPrincipal(identity));
        context.Properties.Items[ReadAtItem] = now.ToString("o", CultureInfo.InvariantCulture);
        context.ShouldRenew = true;
    }

    /// <summary>
    /// The person GitHub says the access token is: none when GitHub refuses the token or when the person belongs to none
    /// of the admitted organisations.
    /// </summary>
    private static async Task<ClaimsIdentity?> IdentityOfAsync(HttpClient github, string accessToken, GitHubSettings settings, CancellationToken cancellation)
    {
        using var user = await ReadAsync(github, accessToken, new Uri(settings.Api, "user"), cancellation);
        using var emails = await ReadAsync(github, accessToken, new Uri(settings.Api, "user/emails?per_page=100"), cancellation);
        using var organisations = await ReadAsync(github, accessToken, new Uri(settings.Api, "user/orgs?per_page=100"), cancellation);
        using var teams = await ReadAsync(github, accessToken, new Uri(settings.Api, "user/teams?per_page=100"), cancellation);
        if (user is null || emails is null || organisations is null || teams is null
            || !organisations.RootElement.EnumerateArray().Any(organisation => settings.Organizations.Contains(Text(organisation, "login"))))
        {
            return null;
        }

        var person = user.RootElement;
        var login = Text(person, "login");
        var claims = new List<Claim>
        {
            new("sub", person.GetProperty("id").GetInt64().ToString(CultureInfo.InvariantCulture)),
            new(CallerName.Claim, login),
            new("name", Text(person, "name") is { Length: > 0 } name ? name : login),
        };
        if (emails.RootElement.EnumerateArray().FirstOrDefault(email => IsTrue(email, "primary") && IsTrue(email, "verified")) is { ValueKind: JsonValueKind.Object } primary)
        {
            claims.Add(new Claim("email", Text(primary, "email")));
            claims.Add(new Claim("email_verified", "true"));
        }

        claims.AddRange(teams.RootElement.EnumerateArray()
            .Select(team => (Organisation: Text(team.GetProperty("organization"), "login"), Team: Text(team, "slug")))
            .Where(team => settings.Organizations.Contains(team.Organisation))
            .Select(team => new Claim(FoundrySecurity.RoleClaim, $"{team.Organisation}/{team.Team}")));
        return new ClaimsIdentity(claims, BrowserSession.SignInScheme, CallerName.Claim, FoundrySecurity.RoleClaim);
    }

    private static async Task<JsonDocument?> ReadAsync(HttpClient github, string accessToken, Uri address, CancellationToken cancellation)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, address);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        request.Headers.UserAgent.Add(new ProductInfoHeaderValue("API-Foundry", "1"));
        using var response = await IdentityProviderExchange.DecidedAsync(await github.SendAsync(request, cancellation), cancellation);
        return response.IsSuccessStatusCode ? JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellation)) : null;
    }

    private static string Text(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString()! : string.Empty;

    private static bool IsTrue(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.True;

    [LoggerMessage(Level = LogLevel.Warning, Message = "The sign-in with GitHub did not complete: {Reason}")]
    private static partial void NotCompleted(ILogger logger, string? reason);

    private static TimeProvider ClockOf(HttpContext context) => context.RequestServices.GetService<TimeProvider>() ?? TimeProvider.System;

    private static string SecretOf(string? file)
    {
        if (file is null)
        {
            throw new ArgumentException("FOUNDRY_BFF_CLIENT_SECRET_FILE: the secret of Foundry's client at GitHub is missing", nameof(file));
        }

        try
        {
            return File.ReadAllText(file).Trim() is { Length: > 0 } secret
                ? secret
                : throw new ArgumentException($"FOUNDRY_BFF_CLIENT_SECRET_FILE: {file} is empty", nameof(file));
        }
        catch (Exception unread) when (unread is IOException or UnauthorizedAccessException)
        {
            throw new ArgumentException($"FOUNDRY_BFF_CLIENT_SECRET_FILE: {file} cannot be read", nameof(file), unread);
        }
    }
}

/// <summary>Foundry's client at GitHub: its id and secret, GitHub's addresses and the organisations whose members may sign in.</summary>
internal sealed record GitHubSettings(
    string ClientId, string Secret, string AuthorizationEndpoint, string TokenEndpoint, Uri Api, IReadOnlySet<string> Organizations);
