using System.Globalization;
using System.Text.RegularExpressions;
using Foundry.Application.Design;
using Foundry.Domain.Catalogue;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Infrastructure.Ai;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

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

    [Fact]
    public void A_list_the_catalogue_or_the_dictionaries_cut_says_where() =>
        Assert.Equal((ApiGuides.Most, DictionaryProposals.MostShown, ContractCoverageViewModel.MostApis),
            (MaximumAfter("\n    ApiGuides:", "guides"), MaximumAfter("\n    DictionaryProposals:", "proposed"), MaximumAfter("\n    TrafficCoverage:", "apis")));

    [Fact]
    public void The_checks_of_a_proposal_are_as_many_as_the_contract_says() =>
        Assert.Equal(Enum.GetValues<DeliveryCheck>().Length, MaximumAfter("\n    ExplainedVerdict:", "checks"));

    [Fact]
    public async Task The_protocols_received_are_as_many_as_the_contract_says()
    {
        await using var host = new FoundryHost();
        using var client = host.CreateClient();
        client.DefaultRequestHeaders.Add(TestIdentity.Header, "checkout-team");

        using var traffic = await client.GetAsync("/api/traffic", TestContext.Current.CancellationToken);

        Assert.Equal((await ContractApiTest.Body(traffic)).GetProperty("protocols").GetArrayLength(), MaximumAfter("\n        endpoint:", "protocols"));
    }

    // Every engine Foundry can use, enabled together: GitHub Copilot CLI and one OpenAI-compatible endpoint.
    [Fact]
    public void The_AI_engines_an_instance_enables_are_as_many_as_the_contract_says()
    {
        var settings = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["foundry:ai:copilot-cli:command"] = "/bin/sh",
            ["foundry:ai:copilot-cli:model"] = "gpt-4.1",
            ["foundry:ai:openai:url"] = "http://localhost:11434/v1",
            ["foundry:ai:openai:model"] = "llama3.1:8b",
        }).Build();
        using var services = new ServiceCollection().AddAiModule(settings).BuildServiceProvider();

        var enabled = services.GetRequiredService<IAiEngineGateway>().Enabled().Count;

        Assert.Equal((enabled, enabled), (MaximumAfter("AiEngineResource_engines\"", "engines"), MaximumAfter("AiAdministrationResource_providers\"", "providers")));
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
