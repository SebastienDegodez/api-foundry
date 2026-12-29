using System.Net;
using System.Text.Json;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// An agent of a contributor through the HTTP API (PRD-access, A6.8): it reads a proposal, and every route that decides on one or opens a pull
/// request is refused to it (403, <c>ReviewNeedsAPerson</c>), when its person does the same by themselves.
/// </summary>
public sealed class AgentReviewApiTest(FoundryHost host) : IClassFixture<FoundryHost>
{
    private const string Item = """{"operation":"GET /orders/{id}","itemName":"nominal-1","reason":"no","path":"request.parameters.id","value":"43"}""";
    private const string PullRequest = """{"forge":"github","repository":"acme/payments","base":"main"}""";

    [Theory]
    [InlineData("POST", "items/accept", Item)]
    [InlineData("POST", "items/reject", Item)]
    [InlineData("POST", "items/correct", Item)]
    [InlineData("POST", "items/cancel-acceptance", Item)]
    [InlineData("POST", "approval", "{}")]
    [InlineData("PUT", "pull-request-description", """{"title":"T","body":"B"}""")]
    [InlineData("POST", "pull-request", PullRequest)]
    public async Task Every_decision_on_a_proposal_is_refused_to_an_agent(string method, string decision, string body)
    {
        var id = await Proposals.Seed(host.Services);

        var (read, before) = await AskAsync(HttpMethod.Get, $"/api/proposals/{id}");
        var (status, refusal) = await AskAsync(new HttpMethod(method), $"/api/proposals/{id}/{decision}", body);
        var (_, after) = await AskAsync(HttpMethod.Get, $"/api/proposals/{id}");

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.Forbidden, "ReviewNeedsAPerson"), (read, status, Proposals.Refusal(refusal)));
        Assert.Equal(before.GetRawText(), after.GetRawText());
    }

    [Theory]
    [InlineData("/api/proposed-contracts/any/accept", "{}")]
    [InlineData("/api/proposed-contracts/any/reject", "{}")]
    [InlineData("/api/audits/correction/pull-request?contract=git:openapi.yaml&digest=d1", "{}")]
    [InlineData("/api/traffic/divergences/contract-update/pull-request?api=Order%20API&version=1.3&digest=d1", "{}")]
    [InlineData("/api/team-folder/dictionaries/names.csv/pull-request", """{"text":"name\nOpera\n","forge":"github","repository":"acme/payments","base":"main"}""")]
    [InlineData("/api/team-folder/settings/pull-request", """{"language":"fr","retentionDays":"7","forge":"github","repository":"acme/payments","base":"main"}""")]
    [InlineData("/api/portal/apis/acme-payments/sdk-repositories/csharp/initialisation", "{}")]
    [InlineData("/api/portal/apis/acme-payments/migration-guides/0000000000000000/accept", """{"explanation":"Use the new route."}""")]
    [InlineData("/api/portal/apis/acme-payments/migration-guides/0000000000000000/reject", "{}")]
    public async Task Nor_does_an_agent_decide_on_a_contract_or_open_its_pull_request(string route, string body)
    {
        var (status, refusal) = await AskAsync(HttpMethod.Post, route, body);

        Assert.Equal((HttpStatusCode.Forbidden, "ReviewNeedsAPerson"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task The_person_decides_by_themselves()
    {
        var id = await Proposals.Seed(host.Services);

        var (status, _) = await AskAsync(HttpMethod.Post, $"/api/proposals/{id}/items/accept", Item, agent: false);

        Assert.Equal(HttpStatusCode.OK, status);
    }

    private async Task<(HttpStatusCode Status, JsonElement Body)> AskAsync(HttpMethod method, string route, string? body = null, bool agent = true)
    {
        using var client = host.CreateClient();
        using var request = Proposals.Request(method, route, json: body is null ? null : JsonDocument.Parse(body).RootElement);
        if (agent)
        {
            request.Headers.Add(TestIdentity.AgentSpaceHeader, Proposals.TeamSpace);
        }

        return await Proposals.SendAsync(client, request);
    }
}
