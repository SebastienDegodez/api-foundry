using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.IntegrationTest.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// Microcks read as the person signed in to the web page (PRD-access A1.5), against a real Keycloak and the Microcks its realm <c>microcks</c>
/// protects: Foundry signs people in at the realm <c>foundry</c>, exchanges the token of their session (RFC 8693), and, Microcks having a realm of
/// its own, turns what it gets into a token of that realm (RFC 7523). Nadia may read and manage in Microcks, Karim is known there without any
/// right, Lucas is not known there. A relay keeps what Microcks receives.
/// </summary>
[Collection(MicrocksServiceAccountTests.TokensOfTheAccount)]
public sealed class MicrocksAsThePersonTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string ImportedApis = "/api/microcks/apis";
    private const string Client = "foundry-bff-microcks";
    private const string ServiceAccount = "service-account-foundry-reader";
    private const string MicrocksRealm = $"http://{SharedInfrastructure.KeycloakAlias}:{SharedInfrastructure.KeycloakPort}/realms/microcks";

    private static readonly RSA Key = RSA.Create(2048);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    // AC-01, AC-02: the token names Nadia, is for Microcks and only reads, though she may manage there; the passes keep the service account.
    [Fact]
    public async Task Nadia_reads_Microcks_with_a_token_of_her_own_that_only_reads()
    {
        using var relay = await ProtectedMicrocksAsync();
        using var host = await HostAsync(relay, "separate-realms", MicrocksRealm);
        using var browser = Browser(host);
        await SignInAsync(browser, "nadia");

        using var first = await browser.GetAsync(ImportedApis, Cancellation);
        using var second = await browser.GetAsync(ImportedApis, Cancellation);

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (first.StatusCode, second.StatusCode));
        var received = Tokens(relay);
        var hers = received.Where(token => NameIn(token) == "nadia").ToList();
        Assert.NotEmpty(hers);
        Assert.All(hers, token => Assert.Equal(
            (MicrocksRealm, "microcks-app", """{"microcks-app":{"roles":["user"]}}"""),
            (token.Issuer, Assert.Single(token.Audiences), token.GetPayloadValue<JsonElement>("resource_access").GetRawText())));
        // The owner of each API is told from all Microcks holds, read by the service account.
        var others = received.Except(hers).ToList();
        Assert.NotEmpty(others);
        Assert.All(others, token => Assert.Equal(ServiceAccount, NameIn(token)));
    }

    [Fact]
    public async Task In_a_realm_shared_with_Microcks_the_token_is_for_the_client_of_Microcks()
    {
        using var relay = new MicrocksRelay(infrastructure.Microcks.GetHttpEndpoint());
        using var host = await HostAsync(relay, "same-realm", audience: null);
        using var browser = Browser(host);
        await SignInAsync(browser, "nadia");

        using var answer = await browser.GetAsync(ImportedApis, Cancellation);

        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        var hers = TokensOf(relay, "nadia");
        Assert.NotEmpty(hers);
        Assert.All(hers, token => Assert.Equal((Realm("foundry"), "microcks-app"), (token.Issuer, Assert.Single(token.Audiences))));
    }

    // AC-06: Microcks refuses Karim, who has no right there; its realm refuses Lucas, whom it does not know (Q3).
    [Theory]
    [InlineData("karim", "claims-team", true)]
    [InlineData("lucas", "payments-team", false)]
    public async Task Whoever_is_refused_is_told_so_and_the_service_account_does_not_read_in_their_place(string person, string teamSpace, bool reachesMicrocks)
    {
        using var relay = await ProtectedMicrocksAsync();
        using var host = await HostAsync(relay, "separate-realms", MicrocksRealm);
        using var browser = Browser(host);
        await SignInAsync(browser, person);

        browser.DefaultRequestHeaders.Add("Foundry-Team-Space", teamSpace);
        using var refused = await browser.GetAsync(ImportedApis, Cancellation);

        var refusal = await refused.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        Assert.Equal((HttpStatusCode.Forbidden, "MicrocksAccessRefused"), (refused.StatusCode, refusal.GetProperty("reason").GetString()));
        Assert.Equal(reachesMicrocks, TokensOf(relay, person).Count > 0);
    }

    // AC-04: a bearer token, as the CLI sends, is not exchanged. Off, the setting changes nothing for the web page either (Q2).
    [Theory]
    [InlineData("separate-realms", false)]
    [InlineData("", true)]
    public async Task Without_an_exchange_the_service_account_reads(string mode, bool onTheWebPage)
    {
        using var relay = await ProtectedMicrocksAsync();
        using var host = await HostAsync(relay, mode, MicrocksRealm);
        using var caller = Browser(host);
        if (onTheWebPage)
        {
            await SignInAsync(caller, "karim");
        }
        else
        {
            caller.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await KeycloakSignIn.BearerAsync(infrastructure, "foundry", "karim"));
        }

        using var answer = await caller.GetAsync(ImportedApis, Cancellation);

        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        Assert.NotEmpty(relay.Authorizations);
        Assert.All(Tokens(relay), token => Assert.Equal(ServiceAccount, NameIn(token)));
    }

    // AC-03: a Microcks no token is asked for.
    [Fact]
    public async Task A_Microcks_without_sign_in_receives_no_token()
    {
        using var relay = new MicrocksRelay(infrastructure.Microcks.GetHttpEndpoint());
        using var host = await HostAsync(relay, "same-realm", audience: null, tokenUrl: string.Empty);
        using var browser = Browser(host);
        await SignInAsync(browser, "nadia");

        using var answer = await browser.GetAsync(ImportedApis, Cancellation);

        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        Assert.NotEmpty(relay.Authorizations);
        Assert.All(relay.Authorizations, Assert.Null);
    }

    [Theory]
    [InlineData("both", null, "FOUNDRY_MICROCKS_PERSON_TOKEN")]
    [InlineData("separate-realms", null, "FOUNDRY_MICROCKS_PERSON_AUDIENCE")]
    public async Task A_setting_that_cannot_work_stops_the_start_and_is_named(string mode, string? audience, string named)
    {
        using var relay = new MicrocksRelay(infrastructure.Microcks.GetHttpEndpoint());
        using var host = await HostAsync(relay, mode, audience);

        Assert.Contains(named, Assert.Throws<ArgumentException>(() => host.CreateClient()).Message, StringComparison.Ordinal);
    }

    // Nobody signs in to the web page of this instance: the mistake is told all the same.
    [Fact]
    public void A_mistaken_setting_stops_an_instance_without_web_page_too()
    {
        using var host = new Host(new()
        {
            ["foundry:otlp:http:port"] = "0",
            ["foundry:otlp:grpc:port"] = "0",
            ["FOUNDRY_OIDC_AUTH_SERVER_URL"] = Realm("foundry"),
            ["foundry:microcks:person-token"] = "both",
        });

        Assert.Contains("FOUNDRY_MICROCKS_PERSON_TOKEN", Assert.Throws<ArgumentException>(() => host.CreateClient()).Message, StringComparison.Ordinal);
    }

    private async Task<MicrocksRelay> ProtectedMicrocksAsync() => new((await infrastructure.ProtectedMicrocksAsync(Cancellation)).GetHttpEndpoint());

    private static List<JsonWebToken> TokensOf(MicrocksRelay relay, string person) => [.. Tokens(relay).Where(token => NameIn(token) == person)];

    private static List<JsonWebToken> Tokens(MicrocksRelay relay) =>
        [.. relay.Authorizations.OfType<string>().Select(authorization => new JsonWebToken(authorization["Bearer ".Length..]))];

    private static string NameIn(JsonWebToken token) => token.GetPayloadValue<string>("preferred_username");

    private string Realm(string name) => KeycloakSignIn.RealmOf(infrastructure, name);

    private static HttpClient Browser(Host host)
    {
        var browser = host.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        browser.DefaultRequestHeaders.Add("X-CSRF", "1");
        return browser;
    }

    private static Task SignInAsync(HttpClient browser, string person) => KeycloakSignIn.AsAsync(browser, "/bff/login", person, "/bff/callback");

    private async Task<Host> HostAsync(MicrocksRelay microcks, string mode, string? audience, string? tokenUrl = null)
    {
        await KeycloakSignIn.RegisterAsync(infrastructure, "foundry", Key, Client);
        await MicrocksTrustsFoundryAsync();
        var folder = Directory.CreateTempSubdirectory("foundry-as-the-person-").FullName;
        var key = Path.Combine(folder, "client.pem");
        await File.WriteAllTextAsync(key, Key.ExportPkcs8PrivateKeyPem(), Cancellation);
        var cookie = Path.Combine(folder, "cookie.key");
        await File.WriteAllTextAsync(cookie, Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)), Cancellation);
        var secret = Path.Combine(folder, "secret");
        await File.WriteAllTextAsync(secret, "foundry-reader-secret", Cancellation);
        return new Host(new()
        {
            ["foundry:otlp:http:port"] = "0",
            ["foundry:otlp:grpc:port"] = "0",
            ["foundry:traffic:tokens-path"] = Path.Combine(AppContext.BaseDirectory, "Simulations", "traffic", "tokens.properties"),
            ["foundry:team-spaces:directory"] = Path.Combine(AppContext.BaseDirectory, "Simulations", "team-spaces"),
            ["foundry:decisions:directory"] = Path.Combine(folder, "decisions"),
            ["FOUNDRY_OIDC_AUTH_SERVER_URL"] = Realm("foundry"),
            ["FOUNDRY_BFF_CLIENT_ID"] = Client,
            ["FOUNDRY_BFF_CLIENT_KEY_FILE"] = key,
            ["FOUNDRY_BFF_COOKIE_KEY_FILE"] = cookie,
            ["foundry:microcks:url"] = microcks.Address.ToString(),
            ["foundry:microcks:timeout"] = "10s",
            ["foundry:microcks:token-url"] = tokenUrl ?? Realm("microcks") + "/protocol/openid-connect/token",
            ["foundry:microcks:client-secret-path"] = secret,
            ["foundry:microcks:person-token"] = mode,
            ["foundry:microcks:person-audience"] = audience,
        });
    }

    /// <summary>
    /// What an operator prepares once in Microcks' realm: it trusts the realm <c>foundry</c> for its assertions, and knows who Nadia and Karim are
    /// there. The issuer of that realm holds the port of the run, so the realm file cannot say it.
    /// </summary>
    private async Task MicrocksTrustsFoundryAsync()
    {
        using var admin = await KeycloakSignIn.AdminAsync(infrastructure);
        using var already = await admin.GetAsync(new Uri("admin/realms/microcks/identity-provider/instances/foundry", UriKind.Relative), Cancellation);
        if (already.IsSuccessStatusCode)
        {
            return;
        }

        using var trusted = await admin.PostAsJsonAsync(new Uri("admin/realms/microcks/identity-provider/instances", UriKind.Relative), new JsonObject
        {
            ["alias"] = "foundry",
            ["providerId"] = "jwt-authorization-grant",
            ["enabled"] = true,
            ["config"] = new JsonObject
            {
                ["issuer"] = Realm("foundry"),
                ["useJwksUrl"] = "true",
                ["jwksUrl"] = $"http://localhost:{SharedInfrastructure.KeycloakPort}/realms/foundry/protocol/openid-connect/certs",
                ["jwtAuthorizationGrantEnabled"] = "true",
            },
        }, Cancellation);
        trusted.EnsureSuccessStatusCode();
        foreach (var person in new[] { "nadia", "karim" })
        {
            using var linked = await admin.PostAsJsonAsync(
                new Uri($"admin/realms/microcks/users/{await IdOfAsync(admin, "microcks", person)}/federated-identity/foundry", UriKind.Relative),
                new JsonObject { ["identityProvider"] = "foundry", ["userId"] = await IdOfAsync(admin, "foundry", person), ["userName"] = person }, Cancellation);
            linked.EnsureSuccessStatusCode();
        }
    }

    private static async Task<string> IdOfAsync(HttpClient admin, string realm, string person) =>
        (await admin.GetFromJsonAsync<JsonArray>(new Uri($"admin/realms/{realm}/users?username={person}&exact=true", UriKind.Relative), Cancellation))![0]!["id"]!.GetValue<string>();

    private sealed class Host(Dictionary<string, string?> settings) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.WitnessTheContract();
            foreach (var (name, value) in settings)
            {
                builder.UseSetting(name, value);
            }
        }
    }
}
