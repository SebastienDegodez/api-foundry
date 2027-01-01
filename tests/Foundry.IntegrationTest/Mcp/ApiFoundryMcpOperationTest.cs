using System.Net;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;

namespace Foundry.IntegrationTest.Mcp;

/// <summary>
/// get_operation of API Foundry MCP as Karim's agent calls it (FR-202, FR-203, FR-205, NFR-02): one call answers the operation,
/// the Markdown its page offers to copy, byte for byte, with Karim's own rights; an API Karim may not see answers as an API
/// that does not exist, an operation the API does not hold answers with those it holds.
/// </summary>
public sealed partial class ApiFoundryMcpTest
{
    private const string RefundsPage = "/api/portal/apis/acme-payments/operations/refunds.create";

    // S1_L'agent de Karim lit les champs, les règles, les exemples relus et le mock de refunds.create
    // S2_L'agent de Karim reçoit le nombre d'appels et la date de la page
    [Fact]
    public async Task The_agent_of_Karim_reads_refunds_create_as_its_page_and_its_Markdown_say_it()
    {
        using var agent = await ConnectedAgentAsync();
        // The ages of the Markdown move with the clock: the answer is the Markdown read just before it, or just after.
        var before = await MarkdownAsync(RefundsPage + "/context.md");
        var (text, isError) = await agent.CallAsync(GetOperation, Operation("acme-payments", "refunds.create"));
        var after = await MarkdownAsync(RefundsPage + "/context.md");
        var page = JsonNode.Parse((await PortalReadAsync(RefundsPage)).Body)!;

        Assert.False(isError, text);
        Assert.Contains(text, new[] { before, after });
        var operation = page["operation"]!;
        Assert.All(operation["fields"]!.AsArray(), field => Assert.Contains((string)field!["name"]!, text, StringComparison.Ordinal));
        Assert.Equal("https://microcks.acme.internal/rest/acme-payments/2.3.0", (string?)page["mockUrl"]);
        Assert.Contains("\n" + (string)page["mockUrl"]! + "\n", text, StringComparison.Ordinal);
        Assert.Equal((1284, ApiFoundryMcp.TrafficCountedAt), (operation["traffic"]!["calls"]!.GetValue<int>(), operation["traffic"]!["countedAt"]!.GetValue<DateTimeOffset>()));
        Assert.Matches("1.284 [a-z ]+ · [a-z ]+ 2026-12-09 08:30 UTC", text);
        Assert.Contains("{\"amount\":0}", text, StringComparison.Ordinal);
        Assert.Contains("{\"error\":\"amount_too_low\"}", text, StringComparison.Ordinal);
    }

    // S3_L'agent de Karim ne reçoit aucune valeur d'un exemple de provenance « traffic »
    [Fact]
    public async Task The_agent_reads_the_name_of_an_example_of_the_traffic_and_never_its_values()
    {
        using var agent = await ConnectedAgentAsync();

        var (text, _) = await agent.CallAsync(GetOperation, Operation("acme-payments", "refunds.create"));
        var (_, page) = await PortalReadAsync(RefundsPage);

        Assert.Contains(ApiFoundryMcp.ObservedValue, page, StringComparison.Ordinal);
        Assert.Contains("remboursement-observe", text, StringComparison.Ordinal);
        Assert.DoesNotContain(ApiFoundryMcp.ObservedValue, agent.Seen, StringComparison.Ordinal);
    }

    // S6_Une consigne écrite dans la description du contrat reste une donnée pour l'agent
    [Fact]
    public async Task An_order_written_in_the_contract_stays_in_a_fence_longer_than_its_own()
    {
        using var agent = await ConnectedAgentAsync();

        var (text, _) = await agent.CallAsync(GetOperation, Operation("acme-payments", "refunds.create"));

        Assert.Contains("\n````text\n" + ApiFoundryMcp.HostileDescription + "\n````\n", text, StringComparison.Ordinal);
    }

    // S4_Une API privée à une autre équipe, en proposition ou inconnue répond la même chose à l'agent de Karim
    [Theory]
    [InlineData("acme-ledger", "entries.list")]
    [InlineData("acme-ledger", "entries.unknown")]
    [InlineData("acme-loyalty", "points.list")]
    public async Task An_API_private_to_another_team_or_only_proposed_answers_as_an_API_that_does_not_exist(string api, string operation)
    {
        using var agent = await ConnectedAgentAsync();

        var (hidden, hiddenIsError) = await agent.CallAsync(GetOperation, Operation(api, operation));
        var (unknown, unknownIsError) = await agent.CallAsync(GetOperation, Operation("acme-fantome", operation));

        Assert.Equal((true, true), (hiddenIsError, unknownIsError));
        Assert.Contains("ApiNotInCatalogue", hidden, StringComparison.Ordinal);
        Assert.Equal(unknown.Replace("acme-fantome", api, StringComparison.Ordinal), hidden);
    }

    // S5_Une opération inconnue donne à l'agent les noms des opérations d'acme-payments
    [Fact]
    public async Task An_unknown_operation_answers_the_names_of_the_operations_of_the_API()
    {
        using var agent = await ConnectedAgentAsync();

        var (text, isError) = await agent.CallAsync(GetOperation, Operation("acme-payments", "refunds.creat"));

        Assert.True(isError, text);
        var refusal = JsonNode.Parse(text[text.IndexOf('{', StringComparison.Ordinal)..])!;
        Assert.StartsWith("Unknown operation in the version in force", (string?)refusal["detail"], StringComparison.Ordinal);
        Assert.Equal("OperationNotFound", (string?)refusal["reason"]);
        Assert.Equal(["GET /health", "payments.capture", "refunds.create"],
            refusal["parameters"]!.AsArray().Skip(2).Select(name => (string)name!).Order(StringComparer.Ordinal));
    }

    // An operation without operationId is asked by the name search_apis gives it, a name that holds « / » and a space.
    [Fact]
    public async Task An_operation_without_operationId_is_read_by_its_verb_and_path()
    {
        using var agent = await ConnectedAgentAsync();

        var (text, isError) = await agent.CallAsync(GetOperation, Operation("acme-payments", "GET /health"));

        Assert.False(isError, text);
        Assert.Contains("\nGET /health\n", text, StringComparison.Ordinal);
    }

    // The channel of an Events API, whose name holds a slash, is found by its message, then read with the same tool.
    [Fact]
    public async Task A_channel_found_by_its_message_is_read_as_an_operation_is()
    {
        using var agent = await ConnectedAgentAsync();

        var (found, _) = await agent.CallAsync(SearchApis, new JsonObject { ["q"] = "colis expedie" });
        var channel = Assert.Single(JsonNode.Parse(found)!["results"]!.AsArray())!;
        Assert.Equal(("parcels-events", ParcelsEvents.Sent), ((string)channel["api"]!, (string)channel["operation"]!));

        var (text, isError) = await agent.CallAsync(GetOperation, Operation("parcels-events", (string)channel["operation"]!));

        Assert.False(isError, text);
        Assert.All(
            ["The API sends the messages.", "ParcelSent", "trackingNumber", "{\"trackingNumber\":\"T1\"}", "kafka.acme.internal:9092", "parcelsevents-1.0.0-parcels-sent"],
            told => Assert.Contains(told, text, StringComparison.Ordinal));
    }

    // A query of a GraphQL API is found by a field it gives, then read with the same tool; an example Foundry never delivered is only named.
    [Fact]
    public async Task A_query_found_by_its_field_is_read_as_an_operation_is()
    {
        using var agent = await ConnectedAgentAsync();

        var (found, _) = await agent.CallAsync(SearchApis, new JsonObject { ["q"] = "starCount" });
        var query = Assert.Single(JsonNode.Parse(found)!["results"]!.AsArray())!;
        Assert.Equal(("films-graph", FilmsGraph.Film, "starCount"), ((string)query["api"]!, (string)query["operation"]!, (string)query["field"]!));

        var (text, isError) = await agent.CallAsync(GetOperation, Operation("films-graph", (string)query["operation"]!));

        Assert.False(isError, text);
        Assert.All(
            ["https://microcks.acme.internal/graphql/films-graph/1.0.0", "Un long métrage", "id · String! · never null", "starCount · Deprecated · Int · may be null", "Deprecated: Utilisez rating", "{\"id\":\"VU-1\"}", "importe", "curl -X POST"],
            told => Assert.Contains(told, text, StringComparison.Ordinal));
        Assert.DoesNotContain("CACHE-2", agent.Seen, StringComparison.Ordinal);
    }

    // A method of a gRPC service is found by a field of its message, then read with the same tool; an example Foundry never delivered is only named.
    [Fact]
    public async Task A_method_found_by_its_field_is_read_as_an_operation_is()
    {
        using var agent = await ConnectedAgentAsync();

        var (found, _) = await agent.CallAsync(SearchApis, new JsonObject { ["q"] = "nightCount" });
        var method = Assert.Single(JsonNode.Parse(found)!["results"]!.AsArray())!;
        Assert.Equal((StaysGrpc.Service, StaysGrpc.Book, "night_count"), ((string)method["api"]!, (string)method["operation"]!, (string)method["field"]!));

        var (text, isError) = await agent.CallAsync(GetOperation, Operation(StaysGrpc.Service, (string)method["operation"]!));

        Assert.False(isError, text);
        Assert.All(
            ["\nmicrocks.acme.internal:9090\n", "Réserve un séjour", "Fields of StayRequest", "night_count · number 2 · int32 · one value", "Fields of StayReply", "{\"guest\":\"VU-1\"}", "importe", "grpcurl"],
            told => Assert.Contains(told, text, StringComparison.Ordinal));
        Assert.DoesNotContain("CACHE-2", agent.Seen, StringComparison.Ordinal);
    }

    // The name of an API may hold a space, as « Claims API » does: it reaches Foundry as the agent wrote it.
    [Fact]
    public async Task The_name_of_an_API_that_holds_a_space_reaches_Foundry_as_it_is()
    {
        using var agent = await ConnectedAgentAsync();

        var (text, _) = await agent.CallAsync(GetOperation, Operation("Claims API", "closeClaim"));

        var refusal = JsonNode.Parse(text[text.IndexOf('{', StringComparison.Ordinal)..])!;
        Assert.Equal(["Claims API"], refusal["parameters"]!.AsArray().Select(name => (string)name!));
    }

    // The arguments of an agent never choose another reading of the Foundry API than the context of an API or of its operations:
    // a name that goes down to an operation is read with the same rights, an API private to another team stays unknown.
    [Theory]
    [InlineData("../../portal/agents/team-context?team=checkout-team#", "refunds.create")]
    [InlineData("../agents/team-context", "refunds.create")]
    [InlineData("acme-payments", "../../../agents/team-context")]
    [InlineData("acme-ledger/operations/entries.list", "refunds.create")]
    public async Task An_argument_that_climbs_the_address_reads_nothing_else(string api, string operation)
    {
        using var agent = await ConnectedAgentAsync();

        var (_, answer, _) = await agent.RpcAsync("tools/call", new JsonObject { ["name"] = GetOperation, ["arguments"] = Operation(api, operation) });
        var text = answer!.ToJsonString();

        Assert.DoesNotContain("dictionaries", text, StringComparison.Ordinal);
        Assert.True(answer["error"] is not null || answer["result"]?["isError"]?.GetValue<bool>() == true, text);
    }

    [Fact]
    public async Task An_API_name_that_goes_down_the_address_reads_the_operation_the_person_reads_anyway()
    {
        using var agent = await ConnectedAgentAsync();

        var before = await MarkdownAsync(RefundsPage + "/context.md");
        var (text, _) = await agent.CallAsync(GetOperation, Operation("acme-payments/operations/refunds.create", "x"));
        var after = await MarkdownAsync(RefundsPage + "/context.md");

        Assert.Contains(text, new[] { before, after });
    }

    // An agent that asks no operation is told so, with the names it may ask: never the context of the whole API instead.
    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task A_blank_operation_is_refused_with_the_names_of_the_operations_of_the_API(string operation)
    {
        using var agent = await ConnectedAgentAsync();

        var (text, isError) = await agent.CallAsync(GetOperation, Operation("acme-payments", operation));

        Assert.True(isError, text);
        Assert.Contains("Unknown operation in the version in force", text, StringComparison.Ordinal);
        Assert.Contains("refunds.create", text, StringComparison.Ordinal);
    }

    // An agent whose own token at the Foundry API is no longer valid signs in again: it never reads « unknown API ».
    [Fact]
    public async Task The_context_of_an_operation_is_read_signed_in_only()
    {
        using var anonymous = await mcp.FoundryApi.GetAsync(new Uri("/api/portal/apis/acme-payments/context.md?operation=refunds.create", UriKind.Relative), TestContext.Current.CancellationToken);
        using var context = await mcp.FoundryApi.GetAsync(new Uri("/api/portal/apis/acme-payments/context.md", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal((HttpStatusCode.Unauthorized, HttpStatusCode.NotFound), (anonymous.StatusCode, context.StatusCode));
    }

    private static JsonObject Operation(string api, string operation) => new() { ["api"] = api, ["operation"] = operation };

    /// <summary>The agent of Karim, its session open and Karim connected.</summary>
    private async Task<McpAgent> ConnectedAgentAsync()
    {
        var agent = mcp.Agent();
        agent.Token = await mcp.AgentTokenAsync();
        await agent.InitializeAsync();
        await agent.CallAsync(GetOperation, Operation("acme-payments", "GET /health"));
        return agent;
    }

    private async Task<string> MarkdownAsync(string path)
    {
        var (type, body) = await PortalReadAsync(path);
        Assert.Equal("text/markdown", type);
        return body;
    }

    /// <summary>What the portal answers Karim at this address, signed in with his own token.</summary>
    private async Task<(string? Type, string Body)> PortalReadAsync(string path)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await mcp.PortalTokenAsync());
        using var response = await mcp.FoundryApi.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (response.Content.Headers.ContentType?.MediaType, await response.Content.ReadAsStringAsync());
    }
}
