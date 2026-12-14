using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// The asynchronous twins of Team context's published queries answer as the synchronous members do (E1.1, E1.3, E1.7, E1.12,
/// E1.18, E1.19, E2.4, E3.4, E3.5, E4.1, E4.5, §11 Isolation), from the same team spaces directory: real temporary files,
/// no double.
/// </summary>
public sealed class TeamSpacePublishedAsyncTest : IDisposable
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly CancellationToken Token = TestContext.Current.CancellationToken;

    private readonly string directory = Directory.CreateTempSubdirectory("team-spaces").FullName;

    public TeamSpacePublishedAsyncTest()
    {
        Write("config.yaml", "seed: 4211\nai: openai\nsources:\n  primary: microcks\ndisabledAlgorithms: [pairwise]\n");
        Write("dictionaries/countries.yaml", "country: [fr, de]\n");
        Write("dictionaries/links.yaml", "links:\n  - {operation: POST /a, target: GET /b, parameters: {p: e}}\n");
        Write("dictionaries/transitions.yaml", "transitions:\n  - {field: status, from: PENDING, to: PAID}\n");
        Write("mappings.yaml", "gherkin:\n  steps:\n    - {pattern: Claire paie, operation: POST /payments}\n"
            + "traffic:\n  - {service: orders-svc, api: Order API, version: \"1.3\"}\n");
        Write("rules/audit.yaml", "version: 3\nsets: [security]\nlevels:\n  audit.naming: disabled\n");
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Fact]
    public async Task The_settings_read_asynchronously_are_the_ones_read_synchronously()
    {
        var folder = new FileSystemTeamFolder(directory);
        var settings = new TeamSpaceSettings(folder, folder);

        AssertSame(settings.Generation(Payments), await settings.GenerationAsync(Payments, Token));
        AssertSame(settings.GenerationIfSeeded(Payments)!, (await settings.GenerationIfSeededAsync(Payments, Token))!);
        Assert.Equal(settings.Dictionaries(Payments), await settings.DictionariesAsync(Payments, Token));
        Assert.Equal(settings.AiChoiceOf(Payments), await settings.AiChoiceOfAsync(Payments, Token));
        Assert.Equal(settings.DisabledAlgorithmsOf(Payments).Names, (await settings.DisabledAlgorithmsOfAsync(Payments, Token)).Names);
        Assert.Single((await settings.DisabledAlgorithmsOfAsync(Payments, Token)).Names);
        Assert.NotNull(await settings.GenerationIfSeededAsync(Payments, Token));
    }

    [Fact]
    public async Task A_team_space_without_a_seed_has_no_seeded_settings_asynchronously()
    {
        Write("config.yaml", "ai: none\n");
        var folder = new FileSystemTeamFolder(directory);

        Assert.Null(await new TeamSpaceSettings(folder, folder).GenerationIfSeededAsync(Payments, Token));
    }

    [Fact]
    public async Task The_mappings_read_asynchronously_are_the_ones_read_synchronously()
    {
        var files = new FileSystemTeamMappings(directory);
        var mappings = new TeamSpaceMappings(files, files);

        Assert.Equal(mappings.GherkinOf(Payments), await mappings.GherkinOfAsync(Payments, Token));
        Assert.Equal(mappings.TrafficOf(Payments), await mappings.TrafficOfAsync(Payments, Token));
        Assert.Single((await mappings.TrafficOfAsync(Payments, Token)).Flows);
    }

    [Fact]
    public async Task The_links_and_transitions_read_asynchronously_are_the_ones_read_synchronously()
    {
        var links = new TeamSpaceLinks(new FileSystemTeamLinks(directory));
        var transitions = new TeamSpaceTransitions(new FileSystemTeamTransitions(directory));

        Assert.Equal(links.Links(Payments), await links.LinksAsync(Payments, Token));
        Assert.Single((await links.LinksAsync(Payments, Token)).Links);
        Assert.Equal(transitions.Transitions(Payments), await transitions.TransitionsAsync(Payments, Token));
        Assert.Single((await transitions.TransitionsAsync(Payments, Token)).Transitions);
    }

    [Fact]
    public async Task The_skills_read_asynchronously_are_the_ones_read_synchronously()
    {
        var skills = new TeamSpaceSkills(new FileSystemTeamSkills(directory));

        var read = await skills.SkillsOfAsync(Payments, Token);

        Assert.Equal(skills.SkillsOf(Payments).Skills, read.Skills);
        Assert.Equal(skills.SkillsOf(Payments).Refusals, read.Refusals);
    }

    [Fact]
    public async Task The_discards_read_asynchronously_are_the_ones_read_synchronously()
    {
        var discards = new TeamSpaceDiscards(new FileMemoryJournal(directory));

        Assert.Equal(discards.DiscardedOf(Payments), await discards.DiscardedOfAsync(Payments, Token));
    }

    [Fact]
    public async Task The_contract_setup_read_asynchronously_is_the_one_read_synchronously()
    {
        var contracts = new TeamSpaceContracts(new FileSystemTeamSetups(directory));

        Assert.Null(await contracts.DeclaredFilesOfAsync(Payments, Token));
        Assert.Equal(contracts.DeclaredFilesOf(Payments), await contracts.DeclaredFilesOfAsync(Payments, Token));
    }

    [Fact]
    public async Task The_audit_rules_and_the_primary_source_read_asynchronously_are_the_ones_read_synchronously()
    {
        var rules = new TeamSpaceAuditRules(new FileSystemTeamAuditRules(directory));
        var sources = new TeamSpacePrimarySources(new FileSystemTeamFolder(directory));

        var choices = await rules.AuditRuleChoicesOfAsync(Payments, Token);
        Assert.Equal(rules.AuditRuleChoicesOf(Payments)!.Version, choices!.Version);
        Assert.Equal(sources.PrimarySourceOf(Payments).Identifier, (await sources.PrimarySourceOfAsync(Payments, Token)).Identifier);
        Assert.Equal(PrimarySource.Microcks.Identifier, (await sources.PrimarySourceOfAsync(Payments, Token)).Identifier);
    }

    [Fact]
    public async Task A_repository_without_a_name_is_owned_in_common_asynchronously()
    {
        var owners = new TeamSpaceRepositoryOwners(new ConfiguredTeamBindings([], []));

        Assert.Equal(ApiOwner.Common(), await owners.OwnerOfAsync(null, Token));
        var repository = new RepositoryName(Forge.GitHub, "payments/order-api");
        Assert.Equal(owners.OwnerOf(repository), await owners.OwnerOfAsync(repository, Token));
    }

    private static void AssertSame(GenerationSettings expected, GenerationSettings actual)
    {
        Assert.Equal(expected with { Disabled = actual.Disabled }, actual);
        Assert.Equal(expected.Disabled.Names, actual.Disabled.Names);
    }

    private void Write(string name, string content)
    {
        var path = Path.Combine(directory, Payments.Value, ".foundry", name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }
}
