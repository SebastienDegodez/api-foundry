using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// Team context's published queries answer from the team spaces directory (E1.1, E1.3, E1.7, E1.12, E1.18, E1.19, E2.4,
/// E3.4, E3.5, E4.1, E4.5, §11 Isolation), without blocking: real temporary files, no double.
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
    public async Task The_settings_are_read_asynchronously()
    {
        var folder = new FileSystemTeamFolder(directory);
        var settings = new TeamSpaceSettings(folder, folder);

        var generation = await settings.GenerationAsync(Payments, Token);
        Assert.Equal(new Seed("4211"), generation.Seed);
        Assert.Equal(generation.Seed, (await settings.GenerationIfSeededAsync(Payments, Token))!.Seed);
        Assert.Equal(["countries.yaml"], (await settings.DictionariesAsync(Payments, Token)).Select(dictionary => dictionary.Name));
        Assert.Equal(new AiProvider("openai"), (await settings.AiChoiceOfAsync(Payments, Token)).Provider);
        Assert.Equal([new AlgorithmName("pairwise")], (await settings.DisabledAlgorithmsOfAsync(Payments, Token)).Names);
    }

    [Fact]
    public async Task A_team_space_without_a_seed_has_no_seeded_settings_asynchronously()
    {
        Write("config.yaml", "ai: none\n");
        var folder = new FileSystemTeamFolder(directory);

        Assert.Null(await new TeamSpaceSettings(folder, folder).GenerationIfSeededAsync(Payments, Token));
    }

    [Fact]
    public async Task The_mappings_are_read_asynchronously()
    {
        var files = new FileSystemTeamMappings(directory);
        var mappings = new TeamSpaceMappings(files, files);

        Assert.Equal(["Claire paie"], (await mappings.GherkinOfAsync(Payments, Token)).Patterns.Select(step => step.Source));
        Assert.Single((await mappings.TrafficOfAsync(Payments, Token)).Flows);
    }

    [Fact]
    public async Task The_links_and_transitions_are_read_asynchronously()
    {
        var links = new TeamSpaceLinks(new FileSystemTeamLinks(directory));
        var transitions = new TeamSpaceTransitions(new FileSystemTeamTransitions(directory));

        Assert.Single((await links.LinksAsync(Payments, Token)).Links);
        Assert.Single((await transitions.TransitionsAsync(Payments, Token)).Transitions);
    }

    [Fact]
    public async Task The_skills_are_read_asynchronously()
    {
        var skills = new TeamSpaceSkills(new FileSystemTeamSkills(directory));

        var read = await skills.SkillsOfAsync(Payments, Token);

        Assert.Empty(read.Skills);
        Assert.Empty(read.Refusals);
    }

    [Fact]
    public async Task The_discards_are_read_asynchronously()
    {
        var discards = new TeamSpaceDiscards(new FileMemoryJournal(directory));

        Assert.Empty(await discards.DiscardedOfAsync(Payments, Token));
    }

    [Fact]
    public async Task The_contract_setup_is_read_asynchronously()
    {
        var contracts = new TeamSpaceContracts(new FileSystemTeamSetups(directory));

        Assert.Null(await contracts.DeclaredFilesOfAsync(Payments, Token));
    }

    [Fact]
    public async Task The_audit_rules_and_the_primary_source_are_read_asynchronously()
    {
        var rules = new TeamSpaceAuditRules(new FileSystemTeamAuditRules(directory));
        var sources = new TeamSpacePrimarySources(new FileSystemTeamFolder(directory));

        var choices = await rules.AuditRuleChoicesOfAsync(Payments, Token);
        Assert.Equal(3, choices!.Version);
        Assert.Equal(PrimarySource.Microcks.Identifier, (await sources.PrimarySourceOfAsync(Payments, Token)).Identifier);
    }

    [Fact]
    public async Task A_repository_without_a_name_is_owned_in_common_asynchronously()
    {
        var owners = new TeamSpaceRepositoryOwners(new ConfiguredTeamBindings([], []));

        Assert.Equal(ApiOwner.Common(), await owners.OwnerOfAsync(null, Token));
        var repository = new RepositoryName(Forge.GitHub, "payments/order-api");
        Assert.Equal(ApiOwner.Common(), await owners.OwnerOfAsync(repository, Token));
    }

    private void Write(string name, string content)
    {
        var path = Path.Combine(directory, Payments.Value, ".foundry", name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }
}
