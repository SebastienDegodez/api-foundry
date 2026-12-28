using System.Net;
using System.Net.Http.Headers;
using Foundry.Application.Design.Published;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// The reads Foundry sends to Microcks: <c>GET</c> requests only. Without a token endpoint, no token is sent. With one, the read
/// carries the token of the person who asks when <paramref name="person"/> gives one, else that of the read-only service account, taken with the
/// client-credentials grant and kept until shortly before it expires; no lock is held while waiting, so an unreachable
/// Microcks or Keycloak never queues the requests behind one another. No answer within the timeout, an error status or a refused
/// token is <see cref="MicrocksUnavailableException"/>, save a person Microcks refuses: <see cref="MicrocksAccessRefusedException"/>, and the
/// service account never reads in their place. A read that may find nothing takes <c>404 Not Found</c> as none.
/// </summary>
internal sealed class MicrocksReads(Uri microcks, TimeSpan timeout, MicrocksServiceAccount serviceAccount, PersonMicrocksToken? person = null)
{
    private static readonly TimeSpan ExpiryMargin = TimeSpan.FromSeconds(30);

    private readonly MicrocksAddress address = new(microcks);
    private Token own = Token.Expired;

    /// <summary>The JSON answer of a <c>GET</c> on this Microcks path, the token renewed when needed, bounded by the timeout.</summary>
    public async Task<JsonTree> GetAsync(string path, CancellationToken cancellation) =>
        (await ReadAsync(path, isAbsent: _ => false, cancellation).ConfigureAwait(false))!;

    /// <summary>The JSON answer of a <c>GET</c> on this Microcks path; none when Microcks answers <c>404 Not Found</c>.</summary>
    public Task<JsonTree?> GetOrNoneAsync(string path, CancellationToken cancellation) => ReadAsync(path, status => status == HttpStatusCode.NotFound, cancellation);

    private async Task<JsonTree?> ReadAsync(string path, Func<HttpStatusCode, bool> isAbsent, CancellationToken cancellation)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, address.Of(path));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        if (serviceAccount.TokenEndpoint is null)
        {
            return await MicrocksExchange.SendAsync(request, timeout, isAbsent, isRefusal: _ => false, cancellation).ConfigureAwait(false);
        }

        var theirs = person is null ? null : await person.OfTheCaller(cancellation).ConfigureAwait(false);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", theirs ?? await OwnTokenAsync(cancellation).ConfigureAwait(false));
        return await MicrocksExchange.SendAsync(
            request, timeout, isAbsent, status => theirs is not null && (status is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden), cancellation).ConfigureAwait(false);
    }

    private async Task<string> OwnTokenAsync(CancellationToken cancellation)
    {
        var current = Volatile.Read(ref own);
        if (current.ValidAt(DateTimeOffset.UtcNow))
        {
            return current.Value;
        }
        var (value, lifetime) = await MicrocksTokens.OwnAsync(serviceAccount, timeout, cancellation).ConfigureAwait(false);
        var renewed = Token.Issued(value, lifetime, DateTimeOffset.UtcNow);
        Volatile.Write(ref own, renewed);
        return renewed.Value;
    }

    /// <summary>A bearer token and the instant from which it must be renewed.</summary>
    private sealed record Token(string Value, long RenewAtMilliseconds)
    {
        public static Token Expired { get; } = new(string.Empty, long.MinValue);

        /// <summary>A token living this long, to renew half-way when that is under the margin before its end.</summary>
        public static Token Issued(string value, TimeSpan lifetime, DateTimeOffset now)
        {
            var milliseconds = (long)lifetime.TotalMilliseconds;
            return new Token(value, now.ToUnixTimeMilliseconds() + milliseconds - Math.Min(milliseconds / 2, (long)ExpiryMargin.TotalMilliseconds));
        }

        public bool ValidAt(DateTimeOffset now) => now.ToUnixTimeMilliseconds() < RenewAtMilliseconds;
    }
}
