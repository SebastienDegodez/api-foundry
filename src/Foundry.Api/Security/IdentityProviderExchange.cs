using System.Net;
using System.Text.Json;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Foundry.Api.Security;

/// <summary>
/// A question asked of the identity provider to keep a session in step with it (<see cref="SessionRenewal"/>,
/// <see cref="GitHubSignIn"/>), or to read Microcks as its person (<see cref="MicrocksPersonToken"/>). A provider that refuses is an answer, which ends the session; one that does not answer for now
/// is <see cref="IdentityProviderUnavailableException"/>, which ends nothing.
/// </summary>
internal static class IdentityProviderExchange
{
    /// <summary>How long Foundry waits for an answer of the identity provider.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>The answer to the question; <see cref="IdentityProviderUnavailableException"/> when the provider gives none, the caller still there.</summary>
    public static async Task<T> AskAsync<T>(Func<Task<T>> question, CancellationToken cancellation)
    {
        try
        {
            return await question();
        }
        catch (Exception unanswered) when (IsUnanswered(unanswered) && !cancellation.IsCancellationRequested)
        {
            throw new IdentityProviderUnavailableException(unanswered);
        }
    }

    /// <summary>The answer, when the provider decided; <see cref="IdentityProviderUnavailableException"/> for one that says to ask again.</summary>
    public static async Task<HttpResponseMessage> DecidedAsync(HttpResponseMessage answer, CancellationToken cancellation)
    {
        if (!await SaysLaterAsync(answer, cancellation))
        {
            return answer;
        }

        answer.Dispose();
        throw new IdentityProviderUnavailableException();
    }

    /// <summary>The tokens the provider gives for this request at its token endpoint; none when it refuses it.</summary>
    public static Task<OpenIdConnectMessage?> TokensAsync(HttpClient provider, string tokenEndpoint, OpenIdConnectMessage request, CancellationToken cancellation) =>
        AskAsync(() => GivenAsync(provider, tokenEndpoint, request, cancellation), cancellation);

    private static async Task<OpenIdConnectMessage?> GivenAsync(HttpClient provider, string tokenEndpoint, OpenIdConnectMessage request, CancellationToken cancellation)
    {
        using var form = new FormUrlEncodedContent(request.Parameters);
        using var response = await DecidedAsync(await provider.PostAsync(new Uri(tokenEndpoint), form, cancellation), cancellation);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        try
        {
            return new OpenIdConnectMessage(await response.Content.ReadAsStringAsync(cancellation));
        }
        catch (ArgumentException notJson)
        {
            throw new IdentityProviderUnavailableException(notJson);
        }
    }

    private static async Task<bool> SaysLaterAsync(HttpResponseMessage answer, CancellationToken cancellation) =>
        answer.StatusCode is HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests or >= HttpStatusCode.InternalServerError
        || (answer.StatusCode == HttpStatusCode.Forbidden && (IsOverQuota(answer) || await NamesALimitAsync(answer, cancellation)));

    /// <summary>GitHub answers 403 too when its quota is spent, told apart from a refusal by these headers, else by its words.</summary>
    private static bool IsOverQuota(HttpResponseMessage answer) =>
        answer.Headers.RetryAfter is not null
        || (answer.Headers.TryGetValues("x-ratelimit-remaining", out var remaining) && remaining.Contains("0"));

    private static async Task<bool> NamesALimitAsync(HttpResponseMessage answer, CancellationToken cancellation) =>
        (await answer.Content.ReadAsStringAsync(cancellation)).Contains("rate limit", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// No answer: the connection, the timeout, a discovery document that cannot be read (<see cref="InvalidOperationException"/>), or
    /// a page in place of JSON, as a proxy gives during a maintenance.
    /// </summary>
    private static bool IsUnanswered(Exception failure) =>
        failure is HttpRequestException or OperationCanceledException or IOException or InvalidOperationException or JsonException;
}
