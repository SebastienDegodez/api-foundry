using System.Net;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The rights of a reader through the HTTP API (A2.2): they read the proposals of the team space, every route that changes it
/// is refused naming the missing right (403, <c>ReaderMayNotChange</c>), the routes that send a body only to read stay open,
/// and a role given or withdrawn counts from the next request on.
/// </summary>
public sealed class ReaderRightsApiTest(FoundryHost host) : IClassFixture<FoundryHost>
{
    private const string Auditors = "acme/auditors";
    private const string Roles = $"/api/admin/team-spaces/{Proposals.TeamSpace}/roles";

    [Fact]
    public async Task A_reader_reads_a_proposal_and_may_not_change_it_until_they_are_contributor()
    {
        var id = await Proposals.Seed(host.Services);
        await GiveAsync("reader");

        var (read, _) = await Send(HttpMethod.Get, $"/api/proposals/{id}");
        var (refused, refusal) = await Send(HttpMethod.Post, $"/api/proposals/{id}/items/accept", Item);
        await GiveAsync("contributor");
        var (accepted, _) = await Send(HttpMethod.Post, $"/api/proposals/{id}/items/accept", Item);

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.Forbidden), (read, refused));
        Assert.Equal("ReaderMayNotChange", Proposals.Refusal(refusal));
        Assert.Contains("API: Modify", refusal.GetProperty("detail").GetString(), StringComparison.Ordinal);
        Assert.True((int)accepted is >= 200 and < 300, $"the contributor was answered {accepted}");
    }

    [Theory]
    [InlineData("POST", "/api/proposals")]
    [InlineData("POST", "/api/proposals/any/items/correct")]
    [InlineData("POST", "/api/proposals/any/approval")]
    [InlineData("POST", "/api/proposals/any/pull-request")]
    [InlineData("PUT", "/api/team-space/setup")]
    [InlineData("POST", "/api/traffic/har")]
    public async Task Every_change_of_the_team_space_is_refused_to_a_reader(string method, string route)
    {
        await GiveAsync("reader");

        var (status, refusal) = await Send(new HttpMethod(method), route, new { });

        Assert.Equal((HttpStatusCode.Forbidden, "ReaderMayNotChange"), (status, Proposals.Refusal(refusal)));
    }

    [Theory]
    [InlineData("/api/contracts")]
    [InlineData("/api/workflows/scenarios")]
    [InlineData("/api/workflows/traffic")]
    public async Task A_route_that_sends_a_body_only_to_read_stays_open_to_a_reader(string route)
    {
        await GiveAsync("reader");

        var (status, _) = await Send(HttpMethod.Post, route, new { });

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, status);
    }

    [Fact]
    public async Task A_role_withdrawn_no_longer_opens_the_team_space_at_the_next_request()
    {
        var id = await Proposals.Seed(host.Services);
        await GiveAsync("reader");
        var (before, _) = await Send(HttpMethod.Get, $"/api/proposals/{id}");

        var (withdrawn, _) = await Send(HttpMethod.Delete, Roles + "?kind=group&name=acme%2Fauditors", groups: "foundry-admins");
        var (after, refusal) = await Send(HttpMethod.Get, $"/api/proposals/{id}", space: Proposals.TeamSpace);

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.Forbidden), (before, withdrawn, after));
        Assert.Equal("NotATeamSpaceMember", Proposals.Refusal(refusal));
    }

    private static object Item => new { operation = Proposals.Operation, itemName = Proposals.Nominal };

    private async Task GiveAsync(string role)
    {
        var (status, _) = await Send(HttpMethod.Put, Roles, new { kind = "group", name = Auditors, role }, "foundry-admins");
        Assert.Equal(HttpStatusCode.OK, status);
    }

    private async Task<(HttpStatusCode Status, System.Text.Json.JsonElement Body)> Send(HttpMethod method, string route, object? body = null,
        string groups = Auditors, string? space = null)
    {
        using var client = host.CreateClient();
        using var request = Proposals.Request(method, route, groups, body);
        if (space is not null)
        {
            request.Headers.Add("Foundry-Team-Space", space);
        }

        return await Proposals.SendAsync(client, request);
    }
}
