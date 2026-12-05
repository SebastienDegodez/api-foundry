using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Foundry.Application.Shared.Design;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// The reads Foundry sends to Microcks: <c>GET</c> requests only, as the read-only service account. With a token endpoint,
/// it takes a token with the client-credentials grant and keeps it until shortly before it expires. Each exchange, body
/// included, is bounded by the timeout; no lock is held while waiting, so an unreachable Microcks or Keycloak never queues
/// the requests behind one another. No answer within the timeout, an error status or a refused token is
/// <see cref="MicrocksUnavailableException"/>.
/// </summary>
internal sealed class MicrocksReads
{
    private static readonly TimeSpan ExpiryMargin = TimeSpan.FromSeconds(30);

    private static readonly HttpClient Client = new() { Timeout = Timeout.InfiniteTimeSpan };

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
    public MicrocksJson Get(string path)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, microcks.Of(path));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        if (serviceAccount.TokenEndpoint is { } endpoint)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ValidToken(endpoint));
        }
        return Send(request);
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
            Content = new StringContent("grant_type=client_credentials", Encoding.UTF8, "application/x-www-form-urlencoded"),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);
        var answer = Send(request);
        var lifetime = TimeSpan.FromSeconds(answer.Path("expires_in").AsLong(60));
        var margin = lifetime / 2 < ExpiryMargin ? lifetime / 2 : ExpiryMargin;
        return new Token(answer.Path("access_token").AsText(), DateTimeOffset.UtcNow + lifetime - margin);
    }

    private MicrocksJson Send(HttpRequestMessage request)
    {
        using var deadline = new CancellationTokenSource(timeout);
        try
        {
            using var response = Client.Send(request, HttpCompletionOption.ResponseContentRead, deadline.Token);
            if (!response.IsSuccessStatusCode)
            {
                throw new MicrocksUnavailableException();
            }
            using var body = response.Content.ReadAsStream(deadline.Token);
            using var document = JsonDocument.Parse(body);
            return new MicrocksJson(document.RootElement.Clone());
        }
        catch (Exception unreachable) when (unreachable is HttpRequestException or OperationCanceledException or JsonException or IOException)
        {
            throw new MicrocksUnavailableException(unreachable);
        }
    }

    /// <summary>A bearer token and the instant from which it must be renewed.</summary>
    private sealed record Token(string Value, DateTimeOffset RenewAt)
    {
        public static Token Expired { get; } = new(string.Empty, DateTimeOffset.MinValue);

        public bool ValidAt(DateTimeOffset now) => now < RenewAt;
    }
}
