using Foundry.Application.Design.Published;
using System.Net;
using System.Text.Json;
using Foundry.Application.Design;
using Foundry.Infrastructure.Microcks;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// Foundry's read-only service account against a Microcks protected by a real Keycloak (realm <c>microcks</c>, client
/// <c>foundry-reader</c>, tokens of 5 seconds, every token issued or refused recorded as an event): the reader takes a
/// client-credentials token at the configured token endpoint, sends it as a bearer to Microcks, which refuses any read
/// without one, keeps it while it is valid and takes a new one once it has expired. A wrong secret, read from a mounted
/// file as the Helm chart does it, leaves Microcks unavailable. (The HTTP answer of Foundry's API is wired in a later
/// epic.)
/// </summary>
[Collection(TokensOfTheAccount)]
public sealed class MicrocksServiceAccountTests(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    /// <summary>The tests that take tokens for <c>foundry-reader</c>, one class at a time: this one counts them.</summary>
    public const string TokensOfTheAccount = "tokens of foundry-reader";

    private const string Client = "foundry-reader";
    private const string Secret = "foundry-reader-secret";
    private const string Issued = "CLIENT_LOGIN";
    private const string Refused = "CLIENT_LOGIN_ERROR";
    private const int Page = 1000;

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan TokenLifespan = TimeSpan.FromSeconds(5);
    private static readonly HttpClient Http = new();

    [Fact]
    public async Task The_token_is_taken_sent_as_a_bearer_and_renewed_once_expired()
    {
        var cancellation = TestContext.Current.CancellationToken;
        var microcks = (await infrastructure.ProtectedMicrocksAsync(cancellation)).GetHttpEndpoint();
        var reader = Reader(microcks, Secret);
        using var anonymous = await Http.GetAsync(new Uri(microcks, "api/services?page=0&size=1"), cancellation);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        var issuedBefore = await EventsAsync(Issued, cancellation);

        await reader.ImportedApisAsync(cancellation);
        await reader.ImportedApisAsync(cancellation);
        Assert.Equal(issuedBefore + 1, await EventsAsync(Issued, cancellation));

        await Task.Delay(TokenLifespan + TimeSpan.FromSeconds(1), cancellation);
        await reader.ImportedApisAsync(cancellation);
        Assert.Equal(issuedBefore + 2, await EventsAsync(Issued, cancellation));
    }

    [Fact]
    public async Task A_wrong_secret_leaves_Microcks_unavailable()
    {
        var cancellation = TestContext.Current.CancellationToken;
        var microcks = (await infrastructure.ProtectedMicrocksAsync(cancellation)).GetHttpEndpoint();
        var refusedBefore = await EventsAsync(Refused, cancellation);

        await Assert.ThrowsAsync<MicrocksUnavailableException>(() => Reader(microcks, "not-the-secret").ImportedApisAsync(cancellation).AsTask());

        Assert.Equal(refusedBefore + 1, await EventsAsync(Refused, cancellation));
    }

    [Fact]
    public async Task A_wrong_secret_in_a_mounted_file_is_Microcks_unavailable()
    {
        var cancellation = TestContext.Current.CancellationToken;
        var microcks = (await infrastructure.ProtectedMicrocksAsync(cancellation)).GetHttpEndpoint();
        var file = Path.GetTempFileName();
        try
        {
            await File.WriteAllTextAsync(file, "not-the-secret\n", cancellation);
            var account = MicrocksServiceAccount.WithSecretFile(TokenEndpoint(), Client, file);

            await Assert.ThrowsAsync<MicrocksUnavailableException>(() => new MicrocksRestContracts(microcks, Timeout, account).ImportedApisAsync(cancellation).AsTask());
        }
        finally
        {
            File.Delete(file);
        }
    }

    private MicrocksRestContracts Reader(Uri microcks, string secret) =>
        new(microcks, Timeout, new MicrocksServiceAccount(TokenEndpoint(), Client, secret));

    private Uri KeycloakAt(string path) => new(new Uri(infrastructure.Keycloak.GetBaseAddress()), path);

    private Uri TokenEndpoint() => KeycloakAt("realms/microcks/protocol/openid-connect/token");

    /// <summary>How many events of this type Keycloak recorded for the client, read page after page (it answers at most one page of 1000).</summary>
    private async Task<int> EventsAsync(string type, CancellationToken cancellation)
    {
        using var admin = await Http.PostAsync(
            KeycloakAt("realms/master/protocol/openid-connect/token"),
            new FormUrlEncodedContent(new Dictionary<string, string> { ["grant_type"] = "password", ["client_id"] = "admin-cli", ["username"] = "admin", ["password"] = "admin" }),
            cancellation);
        using var token = JsonDocument.Parse(await admin.Content.ReadAsStringAsync(cancellation));
        var bearer = token.RootElement.GetProperty("access_token").GetString();
        var count = 0;
        int page;
        do
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, KeycloakAt($"admin/realms/microcks/events?client={Client}&type={type}&first={count}&max={Page}"));
            request.Headers.Authorization = new("Bearer", bearer);
            using var answer = await Http.SendAsync(request, cancellation);
            using var events = JsonDocument.Parse(await answer.Content.ReadAsStringAsync(cancellation));
            page = events.RootElement.GetArrayLength();
            count += page;
        }
        while (page == Page);
        return count;
    }
}
