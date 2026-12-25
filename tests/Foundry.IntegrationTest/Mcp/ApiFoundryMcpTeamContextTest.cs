using System.Net.Http.Headers;
using System.Text.Json.Nodes;

namespace Foundry.IntegrationTest.Mcp;

/// <summary>
/// The team context Karim's agent reads through API Foundry MCP (EP-002-S05, FR-203, FR-205, NFR-02): the tool
/// get_team_context calls <c>GET /api/portal/agents/team-context</c> with Karim's own token, whose claim
/// <c>foundry_space</c> names the space he consented the agent for (checkout-team; the realm's elicitation client writes it,
/// standing in for the consent of the authorization flow). Karim also belongs to loyalty and administers the platform; the
/// team folders are those of tests/Resources/team-context. Same class as <see cref="ApiFoundryMcpTest"/>: one stack of API
/// Foundry MCP for both.
/// </summary>
public sealed partial class ApiFoundryMcpTest
{
    /// <summary>The rule of payments-team no answer to Karim may carry; its accented letters may be escaped in JSON.</summary>
    private const string Witness = "remboursement plafonn";

    // Walking skeleton of S1_L'agent connecté par Karim pour checkout-team lit le dictionnaire, la règle, la mémoire et le skill de checkout-team
    [Fact]
    public async Task S1_Walking_skeleton_the_agent_of_Karim_reads_the_dictionary_devises_of_checkout_team_through_get_team_context()
    {
        using var agent = mcp.Agent();
        agent.Token = await mcp.AgentTokenAsync();
        await agent.InitializeAsync();

        var (text, isError) = await agent.CallAsync(GetTeamContext, new JsonObject());

        Assert.False(isError, text);
        var asked = JsonNode.Parse(text)!["asked"] ?? throw new Xunit.Sdk.XunitException("get_team_context answered no context: " + text);
        Assert.Equal("checkout-team", (string?)asked["team"]);
        var devises = Assert.Single(asked["dictionaries"]!.AsArray(), dictionary => (string?)dictionary!["name"] == "devises.yaml")!;
        Assert.Equal(["EUR", "GBP", "CHF"], devises["items"]!.AsArray().Select(value => (string?)value));
        Assert.Equal(["montants en centimes"], asked["rules"]!["levels"]!.AsArray().Select(level => (string?)level!["rule"]));
        var memory = Assert.Single(asked["memory"]!.AsArray())!;
        Assert.Equal(["le panier expire après 30 minutes"], memory["items"]!.AsArray().Select(value => (string?)value));
        var skill = Assert.Single(asked["skills"]!.AsArray())!;
        Assert.Equal(("payment-test", "écrire un test de paiement"), ((string?)skill["name"], (string?)skill["description"]));
    }

    // NFR-04: a dictionary whose field names a credential is « signalé, valeurs masquées »: its value never reaches the agent
    [Fact]
    public async Task The_agent_of_Karim_reads_the_credential_dictionary_of_checkout_team_flagged_without_its_values()
    {
        using var agent = mcp.Agent();
        agent.Token = await mcp.AgentTokenAsync();
        await agent.InitializeAsync();

        var (text, isError) = await agent.CallAsync(GetTeamContext, new JsonObject());

        Assert.False(isError, text);
        var logins = Assert.Single(JsonNode.Parse(text)!["asked"]!["dictionaries"]!.AsArray(), dictionary => (string?)dictionary!["name"] == "test-logins.yaml")!;
        Assert.Equal(("password", true), ((string?)logins["field"], (bool)logins["credentials"]!));
        Assert.Empty(logins["items"]!.AsArray());
        Assert.DoesNotContain("essai-checkout-1", agent.Seen, StringComparison.Ordinal);
    }

    // AC-02: S2_L'agent de Karim, membre de checkout-team et de loyalty et administrateur, ne peut lire que le contexte de checkout-team
    [Fact]
    public async Task S2_the_agent_of_Karim_of_checkout_team_and_loyalty_and_administrator_may_read_the_context_of_checkout_team_alone()
    {
        using var agent = mcp.Agent();
        agent.Token = await mcp.AgentTokenAsync();
        await agent.InitializeAsync();

        var (own, _) = await agent.CallAsync(GetTeamContext, new JsonObject());
        var (loyalty, _) = await agent.CallAsync(GetTeamContext, new JsonObject { ["team"] = "loyalty" });

        Assert.Equal(["checkout-team"], JsonNode.Parse(own)!["readable"]!.AsArray().Select(team => (string?)team));
        Assert.Null(JsonNode.Parse(loyalty)!["asked"]);
        Assert.DoesNotContain("paliers", loyalty, StringComparison.Ordinal);
    }

    // AC-02: the administration of the platform is no team context, even consented: Karim's own token naming foundry-admins
    [Fact]
    public async Task S2_a_consent_for_the_administrators_group_opens_no_team_context_to_the_agent_of_Karim()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/portal/agents/team-context?team=foundry-admins");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", mcp.PersonToken(consented: "foundry-admins"));

        using var response = await mcp.FoundryApi.SendAsync(request, TestContext.Current.CancellationToken);
        var answer = JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!;

        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(answer["readable"]!.AsArray());
        Assert.Null(answer["asked"]);
    }

    // AC-04: S3_Le contexte de payments-team répond à l'agent de Karim comme celui de l'équipe inexistante « equipe-fantome »
    [Fact]
    public async Task S3_the_context_of_payments_team_answers_the_agent_of_Karim_as_that_of_equipe_fantome()
    {
        using var agent = mcp.Agent();
        agent.Token = await mcp.AgentTokenAsync();
        await agent.InitializeAsync();

        var (payments, paymentsError) = await agent.CallAsync(GetTeamContext, new JsonObject { ["team"] = "payments-team" });
        var (ghost, ghostError) = await agent.CallAsync(GetTeamContext, new JsonObject { ["team"] = "equipe-fantome" });

        Assert.Equal((paymentsError, payments), (ghostError, ghost));
        Assert.Null(JsonNode.Parse(payments)!["asked"]);
    }

    // AC-05: S4_Aucune surface ne montre à l'équipe de Karim la règle « remboursement plafonné à 5 000 € » de payments-team
    [Fact]
    public async Task S4_no_tool_no_Markdown_and_no_page_answers_Karim_the_rule_remboursement_plafonne_of_payments_team()
    {
        using var agent = mcp.Agent();
        agent.Token = await mcp.AgentTokenAsync();
        await agent.InitializeAsync();
        var (_, listed, _) = await agent.RpcAsync("tools/list", new JsonObject());
        var answers = new List<string>();

        // Every tool the server declares, a tool added later included, with no argument and with each text argument set to
        // the name of payments-team, then to words of the rule.
        var tools = listed!["result"]!["tools"]!.AsArray();
        Assert.NotEmpty(tools);
        foreach (var tool in tools)
        {
            var name = (string)tool!["name"]!;
            var properties = tool["inputSchema"]?["properties"]?.AsObject().Select(property => property.Key).ToList() ?? [];
            foreach (var argument in new[] { "payments-team", "remboursement", "plafonné" })
            {
                answers.Add((await agent.CallAsync(name, Arguments(properties, argument))).Text);
            }

            // Karim is connected by now: without a required argument the server answers an error, no result.
            var (_, bare, _) = await agent.RpcAsync("tools/call", new JsonObject { ["name"] = name, ["arguments"] = new JsonObject() });
            answers.Add(bare!.ToJsonString());
        }

        // Every Markdown and every page of the portal Karim opens, as a member of checkout-team.
        foreach (var path in await PortalReadsAsync())
        {
            answers.Add(await PortalAsync(path));
        }

        Assert.All(answers, answer => Assert.DoesNotContain(Witness, answer, StringComparison.Ordinal));
        Assert.DoesNotContain(Witness, agent.Seen, StringComparison.Ordinal);
    }

    private static JsonObject Arguments(IEnumerable<string> properties, string value)
    {
        var arguments = new JsonObject();
        foreach (var property in properties)
        {
            arguments[property] = value;
        }

        return arguments;
    }

    /// <summary>
    /// Every read of the portal: each <c>GET</c> route the host serves (tests/Resources/api/served-operations.txt) that takes
    /// no part of its path, the index of the catalogue, and the Markdown of each API and operation it links to.
    /// </summary>
    private async Task<IReadOnlyList<string>> PortalReadsAsync()
    {
        var routes = (await File.ReadAllLinesAsync(Path.Combine(AppContext.BaseDirectory, "ApiContract", "served-operations.txt")))
            .Where(line => line.StartsWith("GET /", StringComparison.Ordinal) && !line.Contains('{', StringComparison.Ordinal))
            .Select(line => line["GET ".Length..])
            .ToList();
        var index = await PortalAsync("/llms.txt");
        var markdowns = index.Split('(', ')').Where(part => part.EndsWith("context.md", StringComparison.Ordinal)).ToList();
        var operations = new List<string>();
        foreach (var markdown in markdowns)
        {
            operations.AddRange((await PortalAsync(markdown)).Split('(', ')').Where(part => part.EndsWith("context.md", StringComparison.Ordinal) && part != markdown));
        }

        Assert.NotEmpty(markdowns);
        return [.. routes, .. markdowns, .. operations, "/api/portal/agents/team-context?team=payments-team"];
    }

    /// <summary>What the portal answers Karim, signed in with his own token, working in checkout-team.</summary>
    private async Task<string> PortalAsync(string path)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await mcp.PortalTokenAsync());
        request.Headers.Add("Foundry-Team-Space", "checkout-team");
        using var response = await mcp.FoundryApi.SendAsync(request);
        return await response.Content.ReadAsStringAsync();
    }
}
