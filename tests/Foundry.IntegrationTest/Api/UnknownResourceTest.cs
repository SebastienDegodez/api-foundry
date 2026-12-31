using System.Net;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// What the API answers about something that does not exist: an API the catalogue does not hold is <c>ApiNotInCatalogue</c> and a team
/// space Foundry does not know <c>SpaceUnknown</c>, 404, whatever the route asks of them, rather than an empty answer that reads as « nothing yet »
/// or a refusal of the rights.
/// </summary>
public sealed class UnknownResourceTest(FoundryHost host) : IClassFixture<FoundryHost>
{
    private const string Administrator = "foundry-admins";
    private const string Karim = "kind=person&name=karim%40acme.example";

    [Theory]
    [InlineData("GET", "sdk-repositories")]
    [InlineData("GET", "trusted-pipelines")]
    [InlineData("POST", "trusted-pipelines", """{"repository":"payments-team/acme-payments-docs"}""")]
    [InlineData("GET", "proposed-contract")]
    [InlineData("GET", "changes")]
    [InlineData("GET", "subscriptions")]
    [InlineData("POST", "subscriptions", """{"operation":"GET /payments"}""")]
    [InlineData("DELETE", "subscriptions?operation=GET%20%2Fpayments")]
    [InlineData("GET", "migration-guides")]
    [InlineData("GET", "migration-guides/review")]
    [InlineData("GET", "calendar")]
    [InlineData("GET", "calendar/migrations")]
    [InlineData("GET", "contribution")]
    [InlineData("GET", "score")]
    [InlineData("GET", "scoring")]
    [InlineData("POST", "scoring/restart")]
    [InlineData("PUT", "visibility", """{"visibility":"internal"}""")]
    [InlineData("PUT", "recette", """{"address":"https://recette.acme.example"}""")]
    [InlineData("DELETE", "recette")]
    [InlineData("GET", "partners")]
    [InlineData("GET", "partner-mocks")]
    [InlineData("PUT", "partners/lumen-bank")]
    [InlineData("DELETE", "partners/lumen-bank")]
    [InlineData("PUT", "partners/lumen-bank/proposal")]
    [InlineData("DELETE", "partners/lumen-bank/proposal")]
    [InlineData("GET", "partner-masks?operation=GET%20%2Fpayments")]
    [InlineData("PUT", "partner-masks", """{"operation":"GET /payments","masked":true}""")]
    [InlineData("POST", "sdk-repositories/csharp/initialisation")]
    public Task An_API_the_catalogue_does_not_hold_is_unknown_whatever_is_asked_of_it(string method, string route, string? body = null) =>
        AssertUnknownAsync("ApiNotInCatalogue", method, "/api/portal/apis/acme-absent/" + route, Proposals.TeamSpace, body);

    [Fact]
    public Task An_SDK_repository_is_given_for_no_API_the_catalogue_does_not_hold() =>
        AssertUnknownAsync("ApiNotInCatalogue", "PUT", "/api/admin/sdk-repositories/acme-absent/csharp", Administrator, """{"repository":"payments-team/acme-absent-sdk"}""");

    [Theory]
    [InlineData("GET", "roles")]
    [InlineData("PUT", "roles", """{"kind":"group","name":"acme/auditors","role":"reader"}""")]
    [InlineData("DELETE", "roles?kind=group&name=acme%2Fauditors")]
    [InlineData("GET", "personal-tokens")]
    [InlineData("GET", "api-rights")]
    [InlineData("GET", "api-rights/explained?api=acme-payments")]
    [InlineData("PUT", "api-rights", """{"kind":"person","name":"karim@acme.example","api":"acme-payments","right":"manage"}""")]
    [InlineData("DELETE", "api-rights?api=acme-payments&" + Karim)]
    public Task A_team_space_Foundry_does_not_know_is_unknown_whatever_is_asked_in_it(string method, string route, string? body = null) =>
        AssertUnknownAsync("SpaceUnknown", method, "/api/admin/team-spaces/absent-team/" + route, Administrator, body);

    private async Task AssertUnknownAsync(string reason, string method, string path, string groups, string? body)
    {
        using var client = host.CreateClient();
        using var request = ContractApiTest.Request(new HttpMethod(method), path, groups);
        request.Content = body is null ? null : new StringContent(body, System.Text.Encoding.UTF8, "application/json");

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(reason, Proposals.Refusal(await ContractApiTest.Body(response)));
    }
}
