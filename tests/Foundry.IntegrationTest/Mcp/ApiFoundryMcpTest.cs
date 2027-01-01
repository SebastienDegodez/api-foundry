using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Foundry.IntegrationTest.Containers;

namespace Foundry.IntegrationTest.Mcp;

/// <summary>
/// API Foundry MCP as Karim's agent reaches it (EP-002-S03, FR-203, FR-205, NFR-04): at its public address, with an agent
/// token for it, the agent lists the tools, search_apis among them, and calls it; the first call asks Karim to connect in his browser,
/// and the gateway then calls the search of the catalogue of the Foundry API with Karim's own token, never the agent's.
/// The tool answers what the top bar of the portal answers Karim. A token expired or issued for another service is
/// refused before any API is returned, and nothing the agent or the person receives carries a token or a secret.
/// It runs in the collection of the shared Microcks: the Foundry API listens on the port of this machine the containers
/// reach, which the contract test of the HTTP API serves too.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed partial class ApiFoundryMcpTest(ApiFoundryMcp mcp) : IClassFixture<ApiFoundryMcp>
{
    private const string SearchApis = "search_apis";

    private const string GetTeamContext = "get_team_context";

    private const string GetOperation = "get_operation";

    private const string GetChanges = "get_changes";
    private const string GetGuide = "get_guide";

    private const string GetAgentCard = "get_agent_card";

    private const string GetContractText = "get_contract_text";

    private const string GetContractScore = "get_contract_score";

    private const string ScoreContract = "score_contract";

    private const string ProposeContractChange = "propose_contract_change";

    // Walking skeleton of S1_L'agent de Karim trouve acme-payments par le besoin « remboursement », avec son équipe, sa version et ses écarts datés
    [Fact]
    public async Task S1_Walking_skeleton_the_agent_of_Karim_finds_acme_payments_by_the_need_remboursement_through_search_apis()
    {
        using var agent = mcp.Agent();
        agent.Token = await mcp.AgentTokenAsync();

        var (status, initialized) = await agent.InitializeAsync();
        var tools = await agent.ToolsAsync();
        var (text, isError) = await agent.SearchAsync(SearchApis, "remboursement");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.StartsWith("API Foundry MCP", initialized!["result"]!["serverInfo"]!["name"]!.GetValue<string>(), StringComparison.Ordinal);
        Assert.Equal(
            [AnnounceServiceEnd, ChangeApiVisibility, GetAgentCard, GetApiCalendar, GetApiVisibility, GetChanges, GetContractScore, GetContractText, GetGuide, GetOperation, GetSpaceRoles, GetTeamContext, GiveSpaceRole, ProposeContractChange, ScoreContract, SearchApis, WithdrawSpaceRole],
            tools.Order(StringComparer.Ordinal));
        Assert.False(isError, text);
        var found = JsonNode.Parse(text)!["results"]!.AsArray();
        var refunds = Assert.Single(found, result => (string?)result!["operation"] == "refunds.create")!;
        Assert.Equal(
            ("acme-payments", "payments-team", "2.3.0"),
            ((string?)refunds["api"], (string?)refunds["owner"]!["teams"]![0], (string?)refunds["version"]));
        var divergences = refunds["divergences"] ?? throw new Xunit.Sdk.XunitException("search_apis returned acme-payments without its divergences: " + text);
        Assert.Equal((0, 0, 0), (divergences["breaking"]!.GetValue<int>(), divergences["nonBreaking"]!.GetValue<int>(), divergences["accepted"]!.GetValue<int>()));
        Assert.Equal(ApiFoundryMcp.DivergencesCheckedAt, divergences["checkedAt"]!.GetValue<DateTimeOffset>());
    }

    // S2_L'agent de Karim trouve acme-payments par un champ comme par une équipe, comme la barre de recherche du portail pour Karim
    [Theory]
    [InlineData("merchantReference")]
    [InlineData("payments-team")]
    public async Task S2_the_agent_of_Karim_finds_acme_payments_by_a_field_and_by_a_team_as_the_top_bar_of_the_portal_answers_Karim(string term)
    {
        using var agent = mcp.Agent();
        agent.Token = await mcp.AgentTokenAsync();
        await agent.InitializeAsync();

        var (text, isError) = await agent.SearchAsync(SearchApis, term);
        var portal = await PortalSearchAsync(term);

        Assert.False(isError, text);
        Assert.Contains(JsonNode.Parse(text)!["results"]!.AsArray(), result => (string?)result!["api"] == "acme-payments");
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(portal), JsonNode.Parse(text)), $"search_apis answered {text}, the top bar {portal}");
    }

    // #982 AC-01, AC-02: the status of the API found, then its points as the Foundry API answers Karim, who is not of payments-team
    [Fact]
    public async Task The_agent_of_Karim_reads_the_status_of_the_API_it_finds_then_its_points_without_what_its_owner_team_alone_reads()
    {
        using var agent = mcp.Agent();
        agent.Token = await mcp.AgentTokenAsync();
        await agent.InitializeAsync();

        var (found, _) = await agent.SearchAsync(SearchApis, "acme-payments");
        var (text, isError) = await agent.CallAsync(GetContractScore, new JsonObject { ["api"] = "acme-payments" });
        var portal = JsonNode.Parse((await PortalReadAsync("/api/portal/apis/acme-payments/score")).Body)!;

        Assert.False(isError, text);
        var score = JsonNode.Parse(text)!["score"];
        Assert.True(JsonNode.DeepEquals(portal, score), $"get_contract_score answered {text}, the portal {portal}");
        Assert.Null(score!["improvements"]);
        Assert.Equal((string?)portal["agents"]!["status"], (string?)JsonNode.Parse(found)!["results"]![0]!["score"]!["agents"]!["status"]);
    }

    // The agent always receives a document, never an empty answer.
    [Fact]
    public async Task The_points_of_an_unknown_API_are_none_said_so()
    {
        using var agent = mcp.Agent();
        agent.Token = await mcp.AgentTokenAsync();
        await agent.InitializeAsync();

        var (text, isError) = await agent.CallAsync(GetContractScore, new JsonObject { ["api"] = "acme-fantome" });

        Assert.False(isError, text);
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse("""{"score":null,"scoring":null,"explained":null,"contribution":null}"""), JsonNode.Parse(text)), text);
    }

    // #1007: the whole text, its lines and quotes included, reaches the grid; an unreadable one is refused with its reason.
    [Fact]
    public async Task The_agent_of_Karim_reads_the_points_of_a_contract_it_corrected_before_any_import()
    {
        using var agent = mcp.Agent();
        agent.Token = await mcp.AgentTokenAsync();
        await agent.InitializeAsync();
        var contract = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "ContractScore", "quotes-api-1.0.yaml"), TestContext.Current.CancellationToken);

        var (text, isError) = await agent.CallAsync(ScoreContract, new JsonObject { ["contract"] = contract });
        var (refused, refusedIsError) = await agent.CallAsync(ScoreContract, new JsonObject { ["contract"] = "openapi: 3.0.3\ninfo: {}\ninfo: {}\n" });

        Assert.False(isError, text);
        var agents = JsonNode.Parse(text)!["score"]!["agents"]!;
        Assert.Equal((int)agents["possible"]!, (int)agents["earned"]!);
        Assert.True(refusedIsError, refused);
        Assert.Contains("DUPLICATE_KEY", refused, StringComparison.Ordinal);
    }

    // Past the 10 MiB of a request, on the port the gateway calls: refused before it is read whole.
    [Fact]
    public async Task A_contract_too_long_for_a_request_is_refused_at_once()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/portal/agents/contract-score");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await mcp.PortalTokenAsync());
        request.Content = JsonContent.Create(new { contract = new string('a', 11 * 1024 * 1024) });

        using var response = await mcp.FoundryApi.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
    }

    // AC-04: un jeton d'agent de Karim expiré depuis 10 minutes, ou émis pour un autre service qu'API Foundry MCP, est refusé
    [Fact]
    public async Task S4_a_token_expired_ten_minutes_ago_or_issued_for_another_service_is_refused_and_no_API_is_returned()
    {
        using var expired = mcp.Agent();
        expired.Token = mcp.ExpiredAgentToken(TimeSpan.FromMinutes(10));
        using var otherService = mcp.Agent();
        otherService.Token = await mcp.PortalTokenAsync();

        var (expiredStatus, _) = await expired.InitializeAsync();
        var (expiredCall, _, _) = await expired.RpcAsync("tools/call", Call("remboursement"));
        var (otherStatus, _) = await otherService.InitializeAsync();
        var (otherCall, _, _) = await otherService.RpcAsync("tools/call", Call("remboursement"));

        Assert.Equal(
            (HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden, HttpStatusCode.Forbidden),
            (expiredStatus, expiredCall, otherStatus, otherCall));
        Assert.DoesNotContain("acme-payments", expired.Seen, StringComparison.Ordinal);
        Assert.DoesNotContain("acme-payments", otherService.Seen, StringComparison.Ordinal);
    }

    // S3_L'agent de Karim ne trouve ni un terme absent du catalogue ni un terme privé de payments-team
    [Fact]
    public async Task S3_the_agent_of_Karim_finds_neither_carte_cadeau_nor_fraude_and_no_answer_of_the_session_carries_a_token_or_a_secret()
    {
        using var agent = mcp.Agent();
        var token = await mcp.AgentTokenAsync();
        await agent.InitializeAsync();
        agent.Token = token;
        await agent.InitializeAsync();
        await agent.ToolsAsync();

        var (giftCard, _) = await agent.SearchAsync(SearchApis, "carte-cadeau");
        var (fraud, _) = await agent.SearchAsync(SearchApis, "fraude");
        await agent.RpcAsync("tools/call", new JsonObject { ["name"] = "get_api_portal_search", ["arguments"] = new JsonObject { ["q"] = "fraude" } });
        await agent.RpcAsync("tools/call", new JsonObject { ["name"] = SearchApis, ["arguments"] = new JsonObject() });
        agent.Token = mcp.ExpiredAgentToken(TimeSpan.FromMinutes(10));
        await agent.RpcAsync("tools/call", Call("fraude"));

        Assert.True(JsonNode.DeepEquals(JsonNode.Parse("""{"results":[],"total":0}"""), JsonNode.Parse(giftCard)), giftCard);
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(giftCard), JsonNode.Parse(fraud)), fraud);
        var seen = agent.Seen;
        Assert.DoesNotContain(token, seen, StringComparison.Ordinal);
        Assert.DoesNotMatch(Jwt(), seen);
        Assert.All(ApiFoundryMcp.Secrets, secret => Assert.DoesNotContain(secret, seen, StringComparison.Ordinal));
        Assert.DoesNotContain("reshapr", seen, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>What the top bar of the portal answers Karim for this term, signed in with his own token.</summary>
    private async Task<string> PortalSearchAsync(string term) => (await PortalReadAsync("/api/portal/search?q=" + Uri.EscapeDataString(term))).Body;

    private static JsonObject Call(string text) => new() { ["name"] = SearchApis, ["arguments"] = new JsonObject { ["q"] = text } };

    /// <summary>A JSON Web Token: two base64url JSON parts, then a signature.</summary>
    [GeneratedRegex(@"eyJ[A-Za-z0-9_-]{4,}\.eyJ[A-Za-z0-9_-]{4,}")]
    private static partial Regex Jwt();
}
