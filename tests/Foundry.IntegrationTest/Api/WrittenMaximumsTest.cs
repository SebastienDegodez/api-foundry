using System.Globalization;
using System.Text.RegularExpressions;
using Foundry.Domain.Catalogue;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.Contract;

namespace Foundry.IntegrationTest.Api;

/// <summary>The maximum the HTTP API contract writes for a list that no page cuts is one the code keeps (#1022).</summary>
public sealed partial class WrittenMaximumsTest
{
    private static readonly string Contract = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ApiContract", "foundry-api.yaml"));

    [Fact]
    public void A_search_answers_as_many_results_as_the_contract_says() =>
        Assert.Equal((SearchAnswer.MostShown, SearchAnswer.MostShown), (MaximumAfter("CatalogueResource_search\"", "results"), MaximumAfter("    PartnerSearch:", "results")));

    [Theory]
    [InlineData("CatalogueResource_clientGenerator\"", "languages")]
    [InlineData("PartnerResource_clientGenerator\"", "languages")]
    [InlineData("SdkRepositoryResource_ofApi\"", "repositories")]
    public void A_list_by_language_holds_every_language(string operation, string list) =>
        Assert.InRange(ClientLanguage.Delivered.Count, 1, MaximumAfter(operation, list));

    [Fact]
    public void The_list_of_the_audit_rules_holds_every_rule() =>
        Assert.InRange(RuleGroup.All.Sum(group => group.Rules().Count), 1, MaximumAfter("AuditResource_rules\"", "rules"));

    [Fact]
    public async Task The_list_of_the_tools_of_an_agent_holds_every_tool()
    {
        await using var host = new FoundryHost();
        using var client = host.CreateClient();
        client.DefaultRequestHeaders.Add(TestIdentity.Header, "checkout-team");

        using var page = await client.GetAsync("/api/portal/agents", TestContext.Current.CancellationToken);

        Assert.InRange((await ContractApiTest.Body(page)).GetProperty("tools").GetArrayLength(), 1, MaximumAfter("CatalogueResource_agents\"", "tools"));
    }

    /// <summary>The maximum written for this list, the first of this name after this text of the contract.</summary>
    private static int MaximumAfter(string text, string list)
    {
        var after = Contract[Contract.IndexOf(text, StringComparison.Ordinal)..];
        var written = Maximum().Match(after[after.IndexOf($" {list}:\n", StringComparison.Ordinal)..]);
        return int.Parse(written.Groups[1].Value, CultureInfo.InvariantCulture);
    }

    [GeneratedRegex(@"\A \w+:\n +type: ""array""\n +maxItems: (\d+)\n")]
    private static partial Regex Maximum();
}
