using System.Net;
using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The rights of a reader through the HTTP API (A2.2): they read the proposals of the team space, every route that changes it
/// is refused naming the missing right (403, <c>ReaderMayNotChange</c>), the routes that send a body only to read stay open,
/// and a role given or withdrawn counts from the next request on.
/// </summary>
public sealed class ReaderRightsApiTest(FoundryHost host) : IClassFixture<FoundryHost>
{
    private const string Auditors = "acme/auditors";
    private const string Lent = "acme/lent-auditors";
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

    [Fact]
    public async Task A_reader_given_one_API_reviews_its_proposals_and_changes_nothing_else()
    {
        var id = await Proposals.Seed(host.Services);
        var item = new { operation = Proposals.Operation, itemName = Proposals.Nominal, reason = "no", path = "request.parameters.id", value = "43" };
        await GiveAsync("reader", Lent);
        await GiveApiAsync("Another API");

        string[] ofTheProposal = ["items/accept", "items/reject", "items/correct", "items/cancel-acceptance", "approval", "pull-request"];
        foreach (var change in ofTheProposal)
        {
            var body = change == "pull-request" ? new { forge = "github", repository = "acme/payments", @base = "main" } : (object)item;
            var (status, refusal) = await Send(HttpMethod.Post, $"/api/proposals/{id}/{change}", body, Lent);
            Assert.Equal((change, HttpStatusCode.Forbidden, "ReaderMayNotChange"), (change, status, Proposals.Refusal(refusal)));
        }

        var (edited, _) = await Send(HttpMethod.Put, $"/api/proposals/{id}/pull-request-description", new { title = "T", body = "B" }, Lent);
        await GiveApiAsync("Order API");
        var (_, mine) = await Send(HttpMethod.Get, "/api/my-team-spaces", groups: Lent);
        var (accepted, _) = await Send(HttpMethod.Post, $"/api/proposals/{id}/items/accept", item, Lent);
        var (setup, _) = await Send(HttpMethod.Put, "/api/team-space/setup", new { }, Lent);

        Assert.Equal((HttpStatusCode.Forbidden, HttpStatusCode.OK, HttpStatusCode.Forbidden), (edited, accepted, setup));
        var space = Assert.Single(mine.GetProperty("spaces").EnumerateArray());
        Assert.False(space.GetProperty("changeable").GetBoolean());
        Assert.Equal(["Another API", "Order API"], space.GetProperty("changeableApis").EnumerateArray().Select(api => api.GetString()));
    }

    /// <summary>Nothing is found nor well formed: only the barrier in front of the route is told, which knows no API yet.</summary>
    [Theory]
    [InlineData("POST", "/api/proposals")]
    [InlineData("POST", "/api/proposals/scenarios")]
    [InlineData("POST", "/api/proposals/repository")]
    [InlineData("POST", "/api/proposals/microcks")]
    [InlineData("POST", "/api/proposals/any/items/accept")]
    [InlineData("POST", "/api/proposals/any/items/reject")]
    [InlineData("POST", "/api/proposals/any/items/cancel-acceptance")]
    [InlineData("POST", "/api/proposals/any/items/correct")]
    [InlineData("POST", "/api/proposals/any/approval")]
    [InlineData("PUT", "/api/proposals/any/pull-request-description")]
    [InlineData("POST", "/api/proposals/any/pull-request")]
    [InlineData("POST", "/api/workflows/arazzo-examples")]
    [InlineData("POST", "/api/traffic/candidates")]
    public async Task A_route_about_one_API_lets_in_a_reader_given_an_API(string method, string route)
    {
        await GiveAsync("reader", Lent);
        await GiveApiAsync("Another API");

        var (status, _) = await Send(new HttpMethod(method), route, new { }, Lent);

        Assert.NotEqual(HttpStatusCode.Forbidden, status);
    }

    /// <summary>« API: Modify » given to these readers on this API, as the Administration records it.</summary>
    private Task GiveApiAsync(string api)
    {
        var decision = new ApiRightDecision(new ApiRightChange(new HeldApi(GroupName.Named(Lent)!, new ApiName(api)), new ApiRightReplacement(null, ApiRight.Modify)),
            new RoleTrace("Thomas", DateTimeOffset.UnixEpoch));
        return host.Services.GetRequiredService<IApiRightJournalGateway>()
            .RecordAsync(new TeamSpaceId(Proposals.TeamSpace), new RoleDecisionId(Guid.NewGuid()), decision, TestContext.Current.CancellationToken);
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

    private async Task GiveAsync(string role, string group = Auditors)
    {
        var (status, _) = await Send(HttpMethod.Put, Roles, new { kind = "group", name = group, role }, "foundry-admins");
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
