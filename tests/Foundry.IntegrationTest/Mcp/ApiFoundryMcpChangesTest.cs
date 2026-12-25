using System.Net;
using System.Text.Json.Nodes;

namespace Foundry.IntegrationTest.Mcp;

/// <summary>
/// get_changes of API Foundry MCP as Karim's agent calls it (FR-203, FR-205, FR-301, FR-304, NFR-02): one call answers what came
/// into force in acme-orders since the version of his code, the Markdown the Foundry API writes for that version, byte for byte, with
/// Karim's own rights; the past of acme-orders is <see cref="OrdersChanges"/>.
/// </summary>
public sealed partial class ApiFoundryMcpTest
{
    private const string ChangesPage = "/api/portal/apis/" + OrdersChanges.Api + "/changes";

    // S1_L'agent de Karim reçoit chaque changement classé depuis 2.3.0, avec le guide publié entier
    // S2_L'agent de Karim apprend que le guide du retrait de coupon n'est pas publié
    [Fact]
    public async Task The_agent_of_Karim_reads_each_change_since_his_version_with_the_guide_published_whole()
    {
        using var agent = await ConnectedAgentAsync();

        var (text, isError) = await agent.CallAsync(GetChanges, Since(OrdersChanges.Api, "2.3.0"));

        Assert.False(isError, text);
        Assert.Equal(await MarkdownAsync(ChangesPage + ".md?since=2.3.0"), text);
        Assert.Contains("\nChanges since 2.3.0, up to 3.0.0, the version in force.\n", text, StringComparison.Ordinal);
        Assert.Contains("Classification: breaking\n\nMigration guide:\n\n```text\n" + OrdersChanges.Guide + "\n```\n", text, StringComparison.Ordinal);
        Assert.Contains("CustomerId = \"c-1\"", text, StringComparison.Ordinal);
        Assert.Contains("Classification: breaking\n\nmigration guide not published\n", text, StringComparison.Ordinal);
        Assert.Contains("Classification: compatible\n\n### Operation\n", text, StringComparison.Ordinal);
    }

    // S10_Une version seulement proposée est nommée à l'agent, sans ses changements: the page shows them to a person.
    [Fact]
    public async Task A_version_the_page_shows_and_that_is_not_in_force_is_named_without_its_changes()
    {
        using var agent = await ConnectedAgentAsync();

        var (text, _) = await agent.CallAsync(GetChanges, Since(OrdersChanges.Api, "2.3.0"));
        var proposed = Assert.Single(JsonNode.Parse((await PortalReadAsync(ChangesPage)).Body)!["comparisons"]!.AsArray())!;

        Assert.Equal(("3.0.0", "4.0.0"), ((string?)proposed["currentVersion"], (string?)proposed["proposedVersion"]));
        Assert.Contains("\nNot in force yet, its changes are not given here: v3.0.0 → v4.0.0 · proposed by pull request #15 of acme/orders-contracts\n", text, StringComparison.Ordinal);
        Assert.DoesNotContain("total", text, StringComparison.Ordinal);
    }

    // S11_Les appels d'un guide suivent la règle des exemples pour un agent
    [Fact]
    public async Task The_agent_reads_the_text_of_a_guide_whose_calls_hold_a_value_of_a_dictionary_and_never_that_value()
    {
        using var agent = await ConnectedAgentAsync();

        var (text, _) = await agent.CallAsync(GetChanges, Since(OrdersChanges.Api, "2.3.0"));
        await MarkdownAsync(ChangesPage + ".md");

        Assert.Contains("```text\nAnnulez par le service client.\n```\n\nCalls before and after not given:", text, StringComparison.Ordinal);
        Assert.DoesNotContain(OrdersChanges.DictionaryValue, agent.Seen, StringComparison.Ordinal);
    }

    // S3_L'agent de Karim apprend que rien n'a changé depuis la version en vigueur
    [Fact]
    public async Task Nothing_changed_since_the_version_in_force()
    {
        using var agent = await ConnectedAgentAsync();

        var (text, isError) = await agent.CallAsync(GetChanges, Since(OrdersChanges.Api, "3.0.0"));

        Assert.False(isError, text);
        Assert.Contains("\nNo change since 3.0.0, the version in force.\n", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Classification", text, StringComparison.Ordinal);
    }

    // S4_Une version que Foundry ne connaît pas donne à l'agent les versions connues; S5, une version seulement proposée aussi
    [Theory]
    [InlineData("1.0.0", "1.0.0")]
    [InlineData("4.0.0", "4.0.0")]
    [InlineData("", "")]
    [InlineData("  ", "")]
    [InlineData("3.0.0&since=2.3.0#", "3.0.0&since=2.3.0#")]
    [InlineData("${api}", "${api}")]
    public async Task An_unknown_version_answers_the_versions_that_were_in_force(string since, string asked)
    {
        using var agent = await ConnectedAgentAsync();

        var (text, isError) = await agent.CallAsync(GetChanges, Since(OrdersChanges.Api, since));

        Assert.True(isError, text);
        var refusal = JsonNode.Parse(text[text.IndexOf('{', StringComparison.Ordinal)..])!;
        Assert.StartsWith("Unknown version", (string?)refusal["detail"], StringComparison.Ordinal);
        Assert.Equal("VersionNotKnown", (string?)refusal["reason"]);
        Assert.Equal([OrdersChanges.Api, asked, "2.3.0", "3.0.0"], refusal["parameters"]!.AsArray().Select(parameter => (string)parameter!));
    }

    // S6_La version est reconnue quand l'agent l'écrit avec des espaces ou un v
    [Theory]
    [InlineData("v2.3.0")]
    [InlineData(" 2.3.0 ")]
    public async Task A_version_written_with_a_v_or_spaces_reads_the_same_changes(string since)
    {
        using var agent = await ConnectedAgentAsync();

        var (text, _) = await agent.CallAsync(GetChanges, Since(OrdersChanges.Api, since));

        Assert.Equal(await MarkdownAsync(ChangesPage + ".md?since=2.3.0"), text);
    }

    // S7_Une API privée à une autre équipe, en proposition ou inconnue répond la même chose à l'agent de Karim
    [Theory]
    [InlineData("acme-ledger")]
    [InlineData("acme-loyalty")]
    public async Task The_changes_of_an_API_private_to_another_team_or_only_proposed_are_those_of_an_API_that_does_not_exist(string api)
    {
        using var agent = await ConnectedAgentAsync();

        var (hidden, hiddenIsError) = await agent.CallAsync(GetChanges, Since(api, "1.0.0"));
        var (unknown, unknownIsError) = await agent.CallAsync(GetChanges, Since("acme-fantome", "1.0.0"));

        Assert.Equal((true, true), (hiddenIsError, unknownIsError));
        Assert.Contains("ApiNotInCatalogue", hidden, StringComparison.Ordinal);
        Assert.Equal(unknown.Replace("acme-fantome", api, StringComparison.Ordinal), hidden);
    }

    // The gateway does not escape « / » in the name of an API: no other reading of the Foundry API ends with /changes.md.
    [Theory]
    [InlineData("../../portal/agents/team-context?team=checkout-team#")]
    [InlineData("acme-ledger/operations/entries.list")]
    [InlineData("acme-orders/changes?x=")]
    [InlineData("..")]
    [InlineData("")]
    public async Task A_name_that_climbs_or_goes_down_the_address_reads_no_other_resource(string api)
    {
        using var agent = await ConnectedAgentAsync();

        var (_, answer, _) = await agent.RpcAsync("tools/call", new JsonObject { ["name"] = GetChanges, ["arguments"] = Since(api, "2.3.0") });

        Assert.True(answer!["error"] is not null || answer["result"]?["isError"]?.GetValue<bool>() == true, answer.ToJsonString());
    }

    [Fact]
    public async Task The_changes_since_a_version_are_read_signed_in_only()
    {
        using var anonymous = await mcp.FoundryApi.GetAsync(new Uri(ChangesPage + ".md?since=2.3.0", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }

    private static JsonObject Since(string api, string since) => new() { ["api"] = api, ["since"] = since };
}
