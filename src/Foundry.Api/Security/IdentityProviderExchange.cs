using System.Net;

namespace Foundry.Api.Security;

/// <summary>
/// A question asked of the identity provider to keep a session in step with it (<see cref="SessionRenewal"/>,
/// <see cref="GitHubSignIn"/>). A provider that refuses is an answer, which ends the session; one that does not answer for now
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
    public static HttpResponseMessage Decided(HttpResponseMessage answer)
    {
        if (!SaysLater(answer))
        {
            return answer;
        }

        answer.Dispose();
        throw new IdentityProviderUnavailableException();
    }

    private static bool SaysLater(HttpResponseMessage answer) =>
        answer.StatusCode is HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests or >= HttpStatusCode.InternalServerError
        || (answer.StatusCode == HttpStatusCode.Forbidden && IsOverQuota(answer));

    /// <summary>GitHub answers 403 too when its quota is spent, told apart from a refusal by these headers.</summary>
    private static bool IsOverQuota(HttpResponseMessage answer) =>
        answer.Headers.RetryAfter is not null
        || (answer.Headers.TryGetValues("x-ratelimit-remaining", out var remaining) && remaining.Contains("0"));

    /// <summary>No answer: the connection, the timeout, or a discovery document that cannot be read (<see cref="InvalidOperationException"/>).</summary>
    private static bool IsUnanswered(Exception failure) =>
        failure is HttpRequestException or OperationCanceledException or IOException or InvalidOperationException;
}
