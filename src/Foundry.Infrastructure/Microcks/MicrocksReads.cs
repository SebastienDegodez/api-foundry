using System.Net.Http.Headers;
using System.Text;
using Foundry.Application.Shared.Design;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// The reads Foundry sends to Microcks: <c>GET</c> requests only, as the read-only service account. With a token endpoint,
/// it takes a token with the client-credentials grant and keeps it until shortly before it expires. Each exchange, body
/// included, is bounded by the timeout; no lock is held while waiting, so an unreachable Microcks or Keycloak never queues
/// the requests behind one another. No answer within the timeout, an error status or a refused token is
/// <see cref="MicrocksUnavailableException"/>; a read that may find nothing takes <c>404 Not Found</c> as none.
/// </summary>
internal sealed class MicrocksReads
{
    private static readonly TimeSpan ExpiryMargin = TimeSpan.FromSeconds(30);

    /// <summary>Redirects are not followed: a 3xx answer is an error status.</summary>
    private static readonly HttpClient Client = new(new SocketsHttpHandler { AllowAutoRedirect = false }) { Timeout = Timeout.InfiniteTimeSpan };

    private readonly MicrocksAddress microcks;
    private readonly TimeSpan timeout;
    private readonly MicrocksServiceAccount serviceAccount;
    private Token token = Token.Expired;

    public MicrocksReads(Uri microcks, TimeSpan timeout, MicrocksServiceAccount serviceAccount)
    {
        this.microcks = new MicrocksAddress(microcks);
        this.timeout = timeout;
        this.serviceAccount = serviceAccount;
    }

    /// <summary>The JSON answer of a <c>GET</c> on this Microcks path.</summary>
    public JsonTree Get(string path) => Read(path, absentAllowed: false)!;

    /// <summary>The JSON answer of a <c>GET</c> on this Microcks path; none when Microcks answers <c>404 Not Found</c>.</summary>
    public JsonTree? GetOrNone(string path) => Read(path, absentAllowed: true);

    private JsonTree? Read(string path, bool absentAllowed)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, microcks.Of(path));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        if (serviceAccount.TokenEndpoint is { } endpoint)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ValidToken(endpoint));
        }
        return Send(request, absentAllowed);
    }

    private string ValidToken(Uri endpoint)
    {
        var current = Volatile.Read(ref token);
        if (current.ValidAt(DateTimeOffset.UtcNow))
        {
            return current.Value;
        }
        var renewed = RequestToken(endpoint);
        Volatile.Write(ref token, renewed);
        return renewed.Value;
    }

    private Token RequestToken(Uri endpoint)
    {
        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes(serviceAccount.ClientId + ":" + serviceAccount.ClientSecret));
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new StringContent("grant_type=client_credentials", Encoding.UTF8),
        };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/x-www-form-urlencoded");
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);
        var answer = Send(request, absentAllowed: false)!;
        return Token.Issued(answer.Path("access_token").AsText(), answer.Path("expires_in").AsLong(60), DateTimeOffset.UtcNow);
    }

    private JsonTree? Send(HttpRequestMessage request, bool absentAllowed)
    {
        using var deadline = new CancellationTokenSource(timeout);
        try
        {
            using var response = Client.Send(request, HttpCompletionOption.ResponseContentRead, deadline.Token);
            if (absentAllowed && response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return null;
            }
            if (!response.IsSuccessStatusCode)
            {
                throw new MicrocksUnavailableException();
            }
            using var body = new MemoryStream();
            response.Content.ReadAsStream(deadline.Token).CopyTo(body);
            return JsonTree.Read(ResponseText.Of(body.ToArray(), response.Content.Headers.NonValidated.TryGetValues("Content-Type", out var type) ? type.ToString() : null));
        }
        catch (Exception unreachable) when (unreachable is HttpRequestException or OperationCanceledException or FormatException or IOException)
        {
            throw new MicrocksUnavailableException(unreachable);
        }
    }

    /// <summary>A bearer token and the instant from which it must be renewed.</summary>
    private sealed record Token(string Value, long RenewAtMilliseconds)
    {
        /// <summary>Beyond about 31 000 years a lifetime is as good as forever: clamped, so that no date overflows.</summary>
        private const long LongestSeconds = 1_000_000_000_000;

        public static Token Expired { get; } = new(string.Empty, long.MinValue);

        /// <summary>A token living this many seconds, to renew half-way when that is under the margin before its end.</summary>
        public static Token Issued(string value, long lifetimeSeconds, DateTimeOffset now)
        {
            var lifetime = Math.Clamp(lifetimeSeconds, -LongestSeconds, LongestSeconds) * 1000;
            var margin = Math.Min(lifetime / 2, (long)ExpiryMargin.TotalMilliseconds);
            return new Token(value, now.ToUnixTimeMilliseconds() + lifetime - margin);
        }

        public bool ValidAt(DateTimeOffset now) => now.ToUnixTimeMilliseconds() < RenewAtMilliseconds;
    }
}
