using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Foundry.Api.Security;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Access;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The agents a person connects, through the HTTP API (PRD-access, A6.5): a call that names its agent is served within what its person ticked, and nothing
/// else, whatever the rights of the person.
/// </summary>
public sealed class MyAgentsApiTest(FoundryHost host) : IClassFixture<FoundryHost>
{
    private const string Issuer = "https://id.acme.example";
    private const string Agent = "X-Foundry-Agent";
    private const string Rest = """{"client":"assistant","space":"payments-team"}""";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_person_connects_an_agent_that_waits_and_it_does_what_they_ticked()
    {
        await PresentAsync("claire", "claude-code");

        var (listed, page) = await AskAsync(HttpMethod.Get, "/api/my-agents/waiting", "claire");
        var (before, refusal) = await AskAsync(HttpMethod.Get, "/api/portal/agents/team-context", "claire", agent: "claude-code");
        var (connected, _) = await AskAsync(HttpMethod.Post, "/api/my-agents/connections", "claire", """{"client":"claude-code","space":"payments-team"}""");
        var (after, context) = await AskAsync(HttpMethod.Get, "/api/portal/agents/team-context", "claire", agent: "claude-code");
        var (proposed, reason) = await AskAsync(HttpMethod.Post, "/api/proposals", "claire", "{}", "claude-code");

        Assert.Equal((HttpStatusCode.OK, "claude-code"), (listed, page.GetProperty("agents")[0].GetProperty("client").GetString()));
        Assert.Equal((HttpStatusCode.Unauthorized, "AgentNotConnected"), (before, Proposals.Refusal(refusal)));
        Assert.Equal((HttpStatusCode.NoContent, HttpStatusCode.OK), (connected, after));
        Assert.Equal("payments-team", context.GetProperty("readable")[0].GetString());
        Assert.Equal((HttpStatusCode.Forbidden, "AgentMayNotPropose"), (proposed, Proposals.Refusal(reason)));
    }

    [Theory]
    [InlineData("GET", "/api/my-tokens")]
    [InlineData("GET", "/api/my-agents/waiting")]
    [InlineData("POST", "/api/my-agents/connections", Rest)]
    [InlineData("GET", "/api/my-agents")]
    [InlineData("GET", "/api/admin/agents")]
    [InlineData("PATCH", "/api/agents/any", """{"mayPropose":true}""")]
    [InlineData("DELETE", "/api/agents/any")]
    [InlineData("GET", "/api/agents/any/calls")]
    [InlineData("GET", "/api/admin/team-spaces/payments-team/api-rights")]
    [InlineData("POST", "/api/proposals/any/items/accept", "{}")]
    [InlineData("GET", "/api/team-folder/settings")]
    [InlineData("GET", "/api/portal/apis/orders-events/channels?operation=SUBSCRIBE%20orders%2Fcreated")]
    [InlineData("GET", "/api/portal/apis/films-graph/graphql")]
    [InlineData("GET", "/api/portal/apis/films-graph/graphql/operation?operation=QUERY%20film")]
    [InlineData("GET", "/api/portal/apis/acme.payments.v1.RefundService/grpc")]
    [InlineData("GET", "/api/portal/apis/acme.payments.v1.RefundService/grpc/method?method=CreateRefund")]
    public async Task What_no_agent_does_is_refused_to_one_that_may_propose(string method, string route, string? body = null)
    {
        await ConnectAsync("omar", "assistant", mayPropose: true);

        var (status, refusal) = await AskAsync(new HttpMethod(method), route, "omar", body, "assistant");

        Assert.Equal((HttpStatusCode.Forbidden, "AgentNotAccepted"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task An_agent_that_comes_with_the_identity_of_somebody_else_is_served_nothing()
    {
        await ConnectAsync("ines", "claude-code", mayPropose: false);

        var (status, refusal) = await SendAsync(HttpMethod.Get, "/api/portal/agents/team-context", "nadia", null, Reference("ines", "claude-code"));

        Assert.Equal((HttpStatusCode.Unauthorized, "AgentNotConnected"), (status, Proposals.Refusal(refusal)));
    }

    // Anyone reads these pages, but they show more to a person who is signed in: the agent is not that person.
    [Theory]
    [InlineData("/llms.txt")]
    [InlineData("/api/portal/apis/any/context.md")]
    public async Task A_page_open_to_anyone_shows_an_agent_that_is_not_connected_nothing_of_its_person(string page)
    {
        var (status, refusal) = await AskAsync(HttpMethod.Get, page, "claire", agent: "never-connected");

        Assert.Equal((HttpStatusCode.Unauthorized, "AgentNotConnected"), (status, Proposals.Refusal(refusal)));
    }

    [Theory]
    [InlineData("claude-code")]
    [InlineData("a.%%")]
    public async Task A_call_that_names_no_agent_it_can_read_is_refused(string named)
    {
        var (status, refusal) = await SendAsync(HttpMethod.Get, "/api/portal/search?q=order", "claire", null, named);

        Assert.Equal((HttpStatusCode.Forbidden, "AgentNotRecognised"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task A_refused_agent_waits_no_longer()
    {
        await PresentAsync("paul", "assistant");

        var (refused, _) = await AskAsync(HttpMethod.Post, "/api/my-agents/refusals", "paul", """{"client":"assistant"}""");
        var (late, reason) = await AskAsync(HttpMethod.Post, "/api/my-agents/connections", "paul", Rest);

        Assert.Equal((HttpStatusCode.NoContent, HttpStatusCode.NotFound, "AgentNotWaiting"), (refused, late, Proposals.Refusal(reason)));
    }

    [Fact]
    public async Task A_person_changes_then_disconnects_their_agent_and_its_next_call_is_refused()
    {
        await ConnectAsync("lina", "claude-code", mayPropose: true);
        var agent = "/api/agents/" + Reference("lina", "claude-code");
        await AskAsync(HttpMethod.Get, "/api/portal/agents/team-context", "lina", agent: "claude-code");

        var page = await UsedAsync("lina");
        var (changed, _) = await AskAsync(HttpMethod.Patch, agent, "lina", """{"mayPropose":false}""");
        var (proposed, reason) = await AskAsync(HttpMethod.Post, "/api/proposals", "lina", "{}", "claude-code");
        var (somebodyElse, unknown) = await AskAsync(HttpMethod.Delete, agent, "claire");
        var (disconnected, _) = await AskAsync(HttpMethod.Delete, agent, "lina");
        var (after, refusal) = await AskAsync(HttpMethod.Get, "/api/portal/agents/team-context", "lina", agent: "claude-code");

        Assert.Equal(("claude-code", "payments-team", true),
            (page.GetProperty("client").GetString(), page.GetProperty("rights").GetProperty("space").GetString(), page.GetProperty("rights").GetProperty("mayPropose").GetBoolean()));
        Assert.Equal((HttpStatusCode.NoContent, HttpStatusCode.Forbidden, "AgentMayNotPropose"), (changed, proposed, Proposals.Refusal(reason)));
        Assert.Equal((HttpStatusCode.NotFound, "AgentNotFound"), (somebodyElse, Proposals.Refusal(unknown)));
        Assert.Equal((HttpStatusCode.NoContent, HttpStatusCode.Unauthorized, "AgentNotConnected"), (disconnected, after, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task What_an_agent_did_is_kept_refusals_included_without_what_it_asked()
    {
        await ConnectAsync("hugo", "claude-code", mayPropose: false);
        var calls = "/api/agents/" + Reference("hugo", "claude-code") + "/calls";
        // A call is kept once it is answered: the next one waits for it, so that their order is told.
        await AskAsync(HttpMethod.Get, "/api/portal/search?q=secret-word", "hugo", agent: "claude-code");
        await HistoryAsync(calls, "hugo", 1);
        await AskAsync(HttpMethod.Get, "/api/portal/apis/any/context.md", "hugo", agent: "claude-code");
        await HistoryAsync(calls, "hugo", 2);
        await AskAsync(HttpMethod.Post, "/api/proposals", "hugo", "{}", "claude-code");
        await HistoryAsync(calls, "hugo", 3);
        await AskAsync(HttpMethod.Get, "/api/admin/team-spaces/payments-team/roles", "hugo", agent: "claude-code");
        await HistoryAsync(calls, "hugo", 4);
        await AskAsync(HttpMethod.Get, "/api/nowhere/secret-word", "hugo", agent: "claude-code");

        var history = await HistoryAsync(calls, "hugo", 5);
        var (somebodyElse, unknown) = await AskAsync(HttpMethod.Get, calls, "claire");

        Assert.Equal(
            [
                ("unknown", null, null, "failed"),
                ("GET /api/admin/team-spaces/{space}/roles", "payments-team", null, "refused"),
                ("POST /api/proposals", null, null, "refused"),
                ("GET /api/portal/apis/{name}/context.md", "any", "reading", "failed"),
                ("GET /api/portal/search", null, "reading", "done"),
            ],
            history.GetProperty("calls").EnumerateArray().Select(call => (Text(call, "operation"), Text(call, "target"), Text(call, "right"), Text(call, "outcome"))));
        Assert.DoesNotContain("secret-word", history.GetRawText(), StringComparison.Ordinal);
        Assert.Equal((HttpStatusCode.NotFound, "AgentNotFound"), (somebodyElse, Proposals.Refusal(unknown)));

        static string? Text(JsonElement call, string field) => call.GetProperty(field).GetString();
    }

    [Theory]
    [InlineData("PATCH", "not-an-agent", """{"mayPropose":true}""", HttpStatusCode.NotFound, "AgentNotFound")]
    [InlineData("PATCH", "not-an-agent", "{}", HttpStatusCode.NotFound, "AgentNotFound")]
    [InlineData("PATCH", null, "{}", HttpStatusCode.BadRequest, "MalformedRequest")]
    [InlineData("DELETE", "not-an-agent", null, HttpStatusCode.NotFound, "AgentNotFound")]
    public async Task A_change_nobody_can_read_changes_nothing(string method, string? agent, string? body, HttpStatusCode expected, string reason)
    {
        var (status, refusal) = await AskAsync(new HttpMethod(method), "/api/agents/" + (agent ?? Reference("lina", "claude-code")), "lina", body);

        Assert.Equal((expected, reason), (status, Proposals.Refusal(refusal)));
    }

    // The page writes an operation by this name (webui, agentCalls.ts); one that has none is written as the contract writes it.
    [Fact]
    public async Task Each_operation_open_to_an_agent_has_a_name_in_its_history()
    {
        var labels = (await AskAsync(HttpMethod.Get, "/api/messages", "claire")).Body.GetProperty("messages");

        Assert.All(PersonalTokenRoutes.AllOfAgents, operation => Assert.True(labels.TryGetProperty(
            "ui.agentCall." + Regex.Replace(operation.ToLowerInvariant().Replace(" /api/", ".", StringComparison.Ordinal), "[^a-z0-9]+", ".").TrimEnd('.'), out _), operation));
    }

    /// <summary>What an agent did once this many calls, written apart from them, are kept.</summary>
    private async Task<JsonElement> HistoryAsync(string calls, string person, int count)
    {
        while (true)
        {
            var (status, history) = await AskAsync(HttpMethod.Get, calls, person);
            Assert.Equal(HttpStatusCode.OK, status);
            if (history.GetProperty("page").GetProperty("total").GetInt32() >= count)
            {
                return history;
            }

            await Task.Delay(20, Token);
        }
    }

    /// <summary>The only agent of this person once its use, written apart from the call, is told.</summary>
    private async Task<JsonElement> UsedAsync(string person)
    {
        while (true)
        {
            var agent = (await AskAsync(HttpMethod.Get, "/api/my-agents", person)).Body.GetProperty("agents")[0];
            if (agent.GetProperty("lastUsedAt").ValueKind is JsonValueKind.String)
            {
                return agent;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(20), Token);
        }
    }

    private static string Reference(string person, string client) => AgentReference.Of(Of(person, client)).Text;

    private static PersonAgent Of(string person, string client) => new(new PersonId(Issuer, person), AgentClient.Named(client)!);

    /// <summary>What the front of API Foundry MCP does before a call: this agent, whose token was checked, presents itself.</summary>
    private Task PresentAsync(string person, string client) => RecordAsync(agents => agents.Present(Of(person, client), DateTimeOffset.UtcNow));

    private async Task ConnectAsync(string person, string client, bool mayPropose)
    {
        await PresentAsync(person, client);
        await AskAsync(HttpMethod.Post, "/api/my-agents/connections", person, $$"""{"client":"{{client}}","space":"payments-team","mayPropose":{{(mayPropose ? "true" : "false")}}}""");
    }

    private Task RecordAsync(Func<AgentConnections, AgentEntry?> step) =>
        new AgentJournal(host.Services.GetRequiredService<IAgentLines>()).RecordAsync(new RoleDecisionId(Guid.NewGuid()), step, Token);

    private Task<(HttpStatusCode Status, JsonElement Body)> AskAsync(HttpMethod method, string route, string person, string? body = null, string? agent = null) =>
        SendAsync(method, route, person, body, agent is null ? null : Reference(person, agent));

    private async Task<(HttpStatusCode Status, JsonElement Body)> SendAsync(HttpMethod method, string route, string person, string? body, string? named)
    {
        using var client = host.CreateClient();
        using var request = Proposals.Request(method, route, json: body is null ? null : JsonDocument.Parse(body).RootElement);
        request.Headers.Remove(TestIdentity.Header);
        request.Headers.Add(TestIdentity.Header, "payments-team");
        request.Headers.Add(TestIdentity.SubjectHeader, person);
        request.Headers.Add(TestIdentity.IssuerHeader, Issuer);
        request.Headers.Add(TestIdentity.IssuedAtHeader, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (named is not null)
        {
            request.Headers.TryAddWithoutValidation(Agent, named);
        }

        return await Proposals.SendAsync(client, request);
    }
}
