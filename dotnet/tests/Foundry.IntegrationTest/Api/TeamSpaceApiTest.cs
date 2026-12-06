using System.Net;
using System.Text.Json;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The caller's team space and its first launch (EP-014-S02, E5.6) through the host: <c>GET /api/team-space</c>,
/// <c>GET /api/team-space/dictionaries</c> and <c>/api/team-space/setup</c>, read from the caller's own team folder on disk
/// (§11 Isolation). The first launch's adapters are not ported (501 on the real host): their happy paths run on doubles.
/// Java: <c>TeamSpaceApi</c>, <c>FirstLaunchIsolationIT</c>.
/// </summary>
public sealed class TeamSpaceApiTest(TeamSpaceHost host, TeamSpaceDoublesHost doubles) : IClassFixture<TeamSpaceHost>, IClassFixture<TeamSpaceDoublesHost>
{
    [Fact]
    public async Task The_settings_of_the_callers_team_space_are_read_from_its_own_folder()
    {
        using var payments = await host.SendAsync(HttpMethod.Get, "/api/team-space", "payments-team");
        using var seedless = await host.SendAsync(HttpMethod.Get, "/api/team-space", "seedless-team");

        Assert.Equal(HttpStatusCode.OK, payments.StatusCode);
        Assert.Equal("""{"teamSpace":"payments-team","seed":"4211","prLanguage":"fr","examples":"complete"}""", await payments.TextAsync());
        Assert.Equal(JsonValueKind.Null, (await seedless.JsonAsync()).GetProperty("seed").ValueKind);
    }

    [Fact]
    public async Task An_anonymous_caller_reads_no_team_space()
    {
        using var response = await host.SendAsync(HttpMethod.Get, "/api/team-space", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task The_dictionaries_of_the_callers_team_space_only_are_listed()
    {
        using var payments = await host.SendAsync(HttpMethod.Get, "/api/team-space/dictionaries", "payments-team");
        using var none = await host.SendAsync(HttpMethod.Get, "/api/team-space/dictionaries", "no-dictionary-team");

        Assert.Equal(HttpStatusCode.OK, payments.StatusCode);
        Assert.Equal(["iban-fr.csv", "pastry-names.csv", "prices.csv", "vat-numbers.yaml"], (await payments.JsonAsync()).GetProperty("names").Strings());
        Assert.Equal("""{"names":[]}""", await none.TextAsync());
    }

    [Fact]
    public async Task A_caller_of_several_team_spaces_must_choose_the_one_whose_dictionaries_they_read()
    {
        using var response = await host.SendAsync(HttpMethod.Get, "/api/team-space/dictionaries", "payments-team, claims-team");

        await response.AssertRefusedAsync(HttpStatusCode.BadRequest, "TeamSpaceNotChosen");
    }

    [Fact]
    public async Task On_the_real_host_the_first_launch_is_read_from_the_team_folder_and_waits_for_its_journal()
    {
        using var read = await host.SendAsync(HttpMethod.Get, "/api/team-space/setup", "claims-team");
        using var recorded = await host.SendAsync(HttpMethod.Put, "/api/team-space/setup", "claims-team",
            new { repository = "claims/claims-api", contractFiles = "api/*.yaml", delivery = "zip" });

        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        Assert.Equal("claims-team", (await read.JsonAsync()).GetProperty("teamSpace").GetString());
        // claims-team's folder already holds its configuration: a first launch is refused, nothing is written.
        await recorded.AssertRefusedAsync(HttpStatusCode.Conflict, "TeamSpaceConfiguredInRepository");
    }

    [Fact]
    public async Task A_first_launch_is_recorded_under_the_callers_name_and_read_back()
    {
        using var before = await doubles.SendAsync(HttpMethod.Get, "/api/team-space/setup", "audit-team");
        using var recorded = await doubles.SendAsync(HttpMethod.Put, "/api/team-space/setup", "audit-team",
            new { repository = "payments/order-api", contractFiles = "api/*.yaml", delivery = "pull-requests" });
        using var after = await doubles.SendAsync(HttpMethod.Get, "/api/team-space/setup", "audit-team");

        Assert.True((await before.JsonAsync()).GetProperty("firstLaunch").GetBoolean());
        Assert.Equal(HttpStatusCode.OK, recorded.StatusCode);
        Assert.Equal(
            """{"teamSpace":"audit-team","firstLaunch":false,"forge":"github","repository":"payments/order-api","contractFiles":"api/*.yaml","delivery":"pull-requests","microcksUrl":null,"withoutMicrocks":true,"gitHubAppRequired":true,"ai":"none","gitHubAppInstallation":null}""",
            await after.TextAsync());
        Assert.Contains("audit-team by nadia", doubles.Setups.Journal);
    }

    [Fact]
    public async Task A_first_launch_onto_a_repository_not_bound_to_the_team_space_records_nothing()
    {
        using var response = await doubles.SendAsync(HttpMethod.Put, "/api/team-space/setup", "binding-team",
            new { repository = "claims/claims-api", contractFiles = "api/*.yaml", delivery = "zip" });

        await response.AssertRefusedAsync(HttpStatusCode.NotFound, "RepositoryNotReached");
        Assert.DoesNotContain(doubles.Setups.Journal, line => line.StartsWith("binding-team", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_delivery_Foundry_does_not_know_is_a_bad_request_before_anything_is_read()
    {
        using var response = await host.SendAsync(HttpMethod.Put, "/api/team-space/setup", "claims-team",
            new { repository = "claims/claims-api", contractFiles = "api/*.yaml", delivery = "email" }, "en");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("DeliveryChannelNotSupported", (await response.JsonAsync()).GetProperty("reason").GetString());
    }

    [Fact]
    public async Task The_contract_files_of_a_bound_repository_are_counted_on_its_main_branch()
    {
        using var response = await doubles.SendAsync(HttpMethod.Get, "/api/team-space/setup/contracts?repository=payments/order-api&files=api/*.yaml", "payments-team");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("""{"count":2,"paths":["api/order-api.yaml","api/shop-api.yaml"],"truncated":false}""", await response.TextAsync());
    }

    [Fact]
    public async Task Another_teams_repository_is_not_reached_as_if_it_did_not_exist()
    {
        using var response = await host.SendAsync(HttpMethod.Get, "/api/team-space/setup/contracts?repository=claims/claims-api&files=api/*.yaml", "payments-team");

        await response.AssertRefusedAsync(HttpStatusCode.NotFound, "RepositoryNotReached");
    }

    [Fact]
    public async Task A_bound_repository_without_a_forge_configured_is_unavailable()
    {
        using var response = await host.SendAsync(HttpMethod.Get, "/api/team-space/setup/contracts?repository=payments/order-api&files=api/*.yaml", "payments-team");

        await response.AssertRefusedAsync(HttpStatusCode.ServiceUnavailable, "RepositoryUnavailable");
    }
}
