using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The team space of a request (§11 Isolation, PRD H12): the caller's <c>groups</c> are their team spaces, the
/// <c>Foundry-Team-Space</c> header names the one they work in, else their only one; the administrators' group is never
/// a team space. A refusal answers an RFC 9457 problem (status, title, detail in the request's language, reason, parameters).
/// </summary>
public sealed class CallerTeamSpaceTest(FoundryHost host) : IClassFixture<FoundryHost>
{
    private const string Route = "/api/traffic";

    [Fact]
    public async Task An_anonymous_caller_is_refused_401()
    {
        using var response = await Get(groups: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task The_only_team_space_of_the_caller_is_the_one_the_request_works_in()
    {
        using var response = await Get("payments-team");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("fdy_••••••••3f2a", (await Body(response)).GetProperty("maskedToken").GetString());
    }

    [Fact]
    public async Task A_caller_of_several_team_spaces_works_in_the_one_the_header_names()
    {
        using var response = await Get("payments-team, claims-team", "claims-team");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("fdy_••••••••a1m5", (await Body(response)).GetProperty("maskedToken").GetString());
    }

    [Fact]
    public async Task A_caller_of_several_team_spaces_must_choose_one()
    {
        using var response = await Get("payments-team, claims-team, seedless-team");

        await AssertRefusal(response, HttpStatusCode.BadRequest,
            """{"title":"Bad Request","status":400,"detail":"choose your team space with the Foundry-Team-Space header","reason":"TeamSpaceNotChosen","parameters":["Foundry-Team-Space"]}""");
    }

    [Fact]
    public async Task A_team_space_the_caller_does_not_belong_to_is_forbidden()
    {
        using var response = await Get("payments-team, claims-team", "orders-team");

        await AssertRefusal(response, HttpStatusCode.Forbidden,
            """{"title":"Forbidden","status":403,"detail":"you are not a member of team space orders-team","reason":"NotATeamSpaceMember","parameters":["orders-team"]}""");
    }

    [Fact]
    public async Task The_administrators_group_is_never_a_team_space()
    {
        using var alone = await Get("foundry-admins");
        using var named = await Get("payments-team, foundry-admins", "foundry-admins");
        using var beside = await Get("payments-team, foundry-admins");

        Assert.Equal(HttpStatusCode.BadRequest, alone.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, named.StatusCode);
        Assert.Equal(HttpStatusCode.OK, beside.StatusCode);
    }

    [Fact]
    public async Task A_group_that_is_not_a_team_space_name_is_not_one()
    {
        using var response = await Get("payments-team, Not A Team");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task The_refusal_is_written_in_the_language_the_request_accepts()
    {
        using var response = await Get("payments-team, claims-team", "orders-team", "de-DE, fr;q=0.8, en;q=0.5");

        await AssertRefusal(response, HttpStatusCode.Forbidden,
            """{"title":"Forbidden","status":403,"detail":"vous n'êtes pas membre de l'espace orders-team","reason":"NotATeamSpaceMember","parameters":["orders-team"]}""");
    }

    private async Task<HttpResponseMessage> Get(string? groups, string? teamSpace = null, string? languages = null)
    {
        using var client = host.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, Route);
        if (groups is not null)
        {
            request.Headers.Add(TestIdentity.Header, groups);
        }

        if (teamSpace is not null)
        {
            request.Headers.Add("Foundry-Team-Space", teamSpace);
        }

        if (languages is not null)
        {
            request.Headers.Add("Accept-Language", languages);
        }

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private static async Task<JsonElement> Body(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

    private static async Task AssertRefusal(HttpResponseMessage response, HttpStatusCode status, string json)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(json, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }
}
