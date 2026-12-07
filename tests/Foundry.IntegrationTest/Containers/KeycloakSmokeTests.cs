using System.Net;
using System.Text.Json;

namespace Foundry.IntegrationTest.Containers;

public sealed class KeycloakSmokeTests(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private static readonly HttpClient Http = new();

    [Fact]
    public async Task Keycloak_issues_a_token_for_Claire_of_the_microcks_realm()
    {
        var token = TestContext.Current.CancellationToken;
        var form = new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["client_id"] = "microcks-app-js",
            ["username"] = "claire",
            ["password"] = "claire",
        };
        using var request = new FormUrlEncodedContent(form);

        using var response = await Http.PostAsync(
            new Uri(new Uri(infrastructure.Keycloak.GetBaseAddress()), "realms/microcks/protocol/openid-connect/token"), request, token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));
        Assert.False(string.IsNullOrEmpty(body.RootElement.GetProperty("access_token").GetString()));
    }
}
