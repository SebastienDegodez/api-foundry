using System.Net;

namespace Foundry.Infrastructure.Http;

/// <summary>
/// Asks a read (<c>GET</c>) once more when the first attempt met a passing failure: a connection that fails, a 408, a server
/// error, or a 429 that says when to come back. It waits what <c>Retry-After</c> says, and at least a short random time so
/// that replicas do not come back together; an answer that asks for more than <see cref="LongestWait"/> is given as it is, never
/// asked again sooner. The caller's token bounds both attempts and the wait. Any other method goes through once: the first
/// attempt may have been carried out.
/// </summary>
internal sealed class ReadRetry(HttpMessageHandler inner, TimeProvider clock) : DelegatingHandler(inner)
{
    /// <summary>The longest wait before the second attempt: a person waits for the answer.</summary>
    public static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(1);

    private const int ShortestPauseMilliseconds = 100;
    private const int LongestPauseMilliseconds = 300;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Method != HttpMethod.Get)
        {
            return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
        }

        var (answer, wait) = await FirstAsync(request, cancellationToken).ConfigureAwait(false);
        if (answer is not null && wait is null)
        {
            return answer;
        }

        answer?.Dispose();
        await Task.Delay(wait ?? Pause(), clock, cancellationToken).ConfigureAwait(false);
        return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>The first answer and the wait before asking again, none when it stands; no answer when the connection fails.</summary>
    private async Task<(HttpResponseMessage? Answer, TimeSpan? Wait)> FirstAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        try
        {
            var answer = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
            return (answer, WaitAfter(answer));
        }
        catch (HttpRequestException) when (!cancellationToken.IsCancellationRequested)
        {
            return (null, null);
        }
    }

    private TimeSpan? WaitAfter(HttpResponseMessage answer)
    {
        if (answer.StatusCode is not (HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests or >= HttpStatusCode.InternalServerError))
        {
            return null;
        }

        if (AskedWait(answer) is { } asked)
        {
            return asked <= LongestWait ? Longer(asked, Pause()) : null;
        }

        return answer.StatusCode == HttpStatusCode.TooManyRequests ? null : Pause();
    }

    /// <summary>The wait <c>Retry-After</c> asks for, in seconds or until a date; none when the answer names none.</summary>
    private TimeSpan? AskedWait(HttpResponseMessage answer) =>
        answer.Headers.RetryAfter?.Delta ?? (answer.Headers.RetryAfter?.Date - clock.GetUtcNow());

    private static TimeSpan Longer(TimeSpan one, TimeSpan other) => one > other ? one : other;

    private static TimeSpan Pause() =>
        TimeSpan.FromMilliseconds(Random.Shared.Next(ShortestPauseMilliseconds, LongestPauseMilliseconds));
}
