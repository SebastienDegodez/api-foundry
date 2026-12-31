using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Foundry.IntegrationTest.Containers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The OIDC sign-in of the HTTP API (PRD H12), against the <c>foundry</c> realm of the shared Keycloak: a bearer token
/// whose issuer is <c>FOUNDRY_OIDC_AUTH_SERVER_URL</c> and whose audience is <c>FOUNDRY_OIDC_AUDIENCE</c>
/// (<c>microcks-foundry</c> by default), the caller's team spaces read from its <c>groups</c> claim; the probes stay open.
/// Nadia belongs to payments-team, Karim to claims-team.
/// </summary>
public sealed class OidcTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private static readonly HttpClient Keycloak = new();

    [Fact]
    public async Task Nadia_s_token_opens_the_traffic_of_her_only_team_space()
    {
        using var host = new OidcHost(Realm());
        using var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await TokenOf("nadia"));

        using var response = await client.GetAsync("/api/traffic", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var listener = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("fdy_••••••••3f2a", listener.GetProperty("maskedToken").GetString());
    }

    [Fact]
    public async Task Karim_cannot_name_a_team_space_of_which_he_is_no_member()
    {
        using var host = new OidcHost(Realm());
        using var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await TokenOf("karim"));
        client.DefaultRequestHeaders.Add("Foundry-Team-Space", "payments-team");

        using var response = await client.GetAsync("/api/traffic", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task No_token_a_forged_one_or_one_for_another_audience_is_refused_401_and_the_probes_and_the_labels_stay_open()
    {
        using var host = new OidcHost(Realm());
        using var client = host.CreateClient();
        var token = await TokenOf("nadia");
        using var otherAudience = new OidcHost(Realm(), "another-client");
        using var otherClient = otherAudience.CreateClient();
        otherClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var anonymous = await client.GetAsync("/api/portal/catalogue", TestContext.Current.CancellationToken);
        using var labels = await client.GetAsync("/api/messages", TestContext.Current.CancellationToken);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token[..^4] + "AAAA");
        using var forged = await client.GetAsync("/api/portal/catalogue", TestContext.Current.CancellationToken);
        using var wrongAudience = await otherClient.GetAsync("/api/portal/catalogue", TestContext.Current.CancellationToken);
        using var probe = await client.GetAsync("/q/health/live", TestContext.Current.CancellationToken);

        Assert.Equal(
            (HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.OK, HttpStatusCode.OK),
            (anonymous.StatusCode, forged.StatusCode, wrongAudience.StatusCode, probe.StatusCode, labels.StatusCode));
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Forbidden)]
    [InlineData("another-client", HttpStatusCode.Forbidden)]
    [InlineData("another-client, microcks-foundry", HttpStatusCode.OK)]
    public async Task An_administrator_s_token_administers_only_from_a_client_the_instance_names(string? personClients, HttpStatusCode expected)
    {
        using var host = new OidcHost(Realm(), personClients: personClients, administrators: "payments-team");
        using var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await TokenOf("nadia"));

        using var response = await client.GetAsync("/api/admin/ai-providers", TestContext.Current.CancellationToken);

        Assert.Equal(expected, response.StatusCode);
    }

    private string Realm() => new Uri(new Uri(infrastructure.Keycloak.GetBaseAddress()), "realms/foundry").ToString();

    private async Task<string> TokenOf(string user)
    {
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["client_id"] = "microcks-foundry",
            ["client_secret"] = "foundry-test-secret",
            ["username"] = user,
            ["password"] = user + "-password",
        });
        using var response = await Keycloak.PostAsync(new Uri(Realm() + "/protocol/openid-connect/token"), form, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return body.RootElement.GetProperty("access_token").GetString()!;
    }

    /// <summary>The host with OIDC on, as the Helm chart starts it: the realm and, when given, another audience.</summary>
    private sealed class OidcHost(string realm, string? audience = null, string? personClients = null, string? administrators = null) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.WitnessTheContract();
            builder.UseSetting("foundry:otlp:http:port", "0");
            builder.UseSetting("foundry:otlp:grpc:port", "0");
            builder.UseSetting("foundry:traffic:tokens-path", Path.Combine(AppContext.BaseDirectory, "Simulations", "traffic", "tokens.properties"));
            builder.UseSetting("foundry:team-spaces:directory", Path.Combine(AppContext.BaseDirectory, "Simulations", "team-spaces"));
            builder.UseSetting("FOUNDRY_OIDC_AUTH_SERVER_URL", realm);
            if (administrators is not null)
            {
                builder.UseSetting("foundry:admin:group", administrators);
            }

            if (personClients is not null)
            {
                builder.UseSetting("FOUNDRY_OIDC_PERSON_CLIENTS", personClients);
            }

            if (audience is not null)
            {
                builder.UseSetting("FOUNDRY_OIDC_AUDIENCE", audience);
            }
        }
    }
}
