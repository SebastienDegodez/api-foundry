using Foundry.UnitTest.AgentCards;
using Foundry.UnitTest.Authorization;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.TeamSpace;
// Bindings of agent-search.feature: what the tool search_apis of API Foundry MCP answers the agent of Karim, at the
// use-case level (EP-002-S03, FR-203, FR-205, FR-106, FR-102, NFR-02). The tool calls the search of the catalogue of the
// portal on Karim's behalf, with his own token, so the agent's search is SearchCatalogueUseCase, the one the top bar of the
// portal calls: no team space is asked, the internal view is read for everyone. A pass of the projection
// (ProjectCatalogueUseCase, then ProjectApiOperationsUseCase) lists acme-payments, owned by payments-team, keeps the
// operations its contract describes (tests/Resources/reference/agent-search) and its contract / traffic divergences as
// they were counted. By the test placement rules of the repository (Foundry.UnitTest runs no container), Microcks, the
// bindings of the instance, the counts of the divergences and the stores are the in-memory doubles of CatalogueSources;
// the private data of payments-team is held beside them in memory, which nothing the search reaches reads. The gateway,
// its tokens and the answers it sends the agent are the integration test of API Foundry MCP (Foundry.IntegrationTest/Mcp).
// The values no step states (the hour of the check of the divergences, the date of the pass) are the neutral constants
// below, read by no assertion. Dates in UTC.
using Foundry.UnitTest.NominalExamples;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Design;
using Foundry.Toolkit.Messages;
using Reqnroll;

namespace Foundry.UnitTest.Catalogue;

[Binding]
[Scope(Tag = "agent-search")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class AgentSearchSteps
{
    /// <summary>The hour of the day the divergences were checked: the step names the day alone.</summary>
    private static readonly TimeSpan CheckedAtHour = new(10, 20, 0);

    /// <summary>The pass of the projection, after the check of the divergences.</summary>
    private static readonly DateTimeOffset PassAt = new(2026, 12, 9, 10, 20, 0, TimeSpan.Zero);

    private static readonly string Contracts = Path.Combine(AppContext.BaseDirectory, "Catalogue", "reference", "agent-search");

    private readonly CatalogueSources sources = new();
    private readonly InstanceClock passClock = new() { Now = PassAt };
    private readonly ProjectCatalogueUseCase project;
    private readonly ProjectApiOperationsUseCase projectOperations;
    private readonly SearchCatalogueUseCase search;
    private readonly List<string> privateTerms = [];
    private readonly List<CatalogueSearchViewModel> found = [];
    private string? searched;

    public AgentSearchSteps()
    {
        var shapes = new YamlContractShapes();
        project = new ProjectCatalogueUseCase(
            new DesignServedApiOwnerships(new OwnedApisOfDesign(new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader()))),
            new ProposedVersionSourcesReader(
                sources,
                new ContractGovernanceVersions(new ContractIdentities(shapes)),
                new TestDesignImportedContracts(new ImportedContractTextsOfDesign(sources)),
                new ContractGovernanceCompatibility(new ContractCompatibilities(shapes)),
                new ContractGovernanceAudits(new ImportedContractAudits(
                    new DesignImportedContractTexts(new ImportedContractTextsOfDesign(sources)), new YamlContractOutlines(),
                        new TeamAuditRuleChoices(new TeamSpaceAuditRules(sources)))),
                sources),
            sources,
            passClock,
            NoProposedApis.Instance);
        projectOperations = new ProjectApiOperationsUseCase(
            sources, new PublishedContractTexts(new ImportedContractTextsOfDesign(sources), new ContractOperationsDescriptions(new YamlContractDescriptions()), NoEventOperations.Instance), sources, sources, NoExampleRequests.Instance);
        search = new SearchCatalogueUseCase(sources, SearchedIn.Of(sources), NoAgentCards.Instance, new AgentCardReader(), SignedInUser.MemberOf());
    }

    /// <summary>acme-payments imported with its contract, by the importer of a repository bound to payments-team.</summary>
    [Given(@"^le catalogue liste (\S+), de (\S+), en version (\S+), dont l'opération (\S+) est du groupe « (\S+) » et porte le champ (\S+)$")]
    public void TheCatalogueListsTheApi(string name, string team, string version, string operation, string group, string field)
    {
        var api = ApiIdentity.Of(name, version);
        var contract = $"{name}-{version}.yaml";
        var text = File.ReadAllText(Path.Combine(Contracts, contract));
        Assert.All([operation, "tags: [" + group + "]", field], declared => Assert.Contains(declared, text, StringComparison.Ordinal));
        sources.Bind(new TeamBinding(new TeamSpaceId(team), new RepositoryScope(Forge.GitHub, team + "/" + name)));
        sources.ImportApi(new ImportedApi(api, [new RepositoryName(Forge.GitHub, team + "/" + name)], []));
        sources.Hold(api, new ContractDocument(contract, text));
    }

    /// <summary>The divergences counted of the API in force, none, checked that day; then the pass of the projector keeps them.</summary>
    [Given(@"^ses écarts contrat / trafic ont été vérifiés le (\d{4}-\d{2}-\d{2}) sans aucun écart$")]
    public async Task ItsDivergencesWereCheckedWithoutAny(string day)
    {
        var api = Assert.Single(sources.ImportedApis()).Api;
        sources.Count(new CountedApiDivergences(api, 0, 0, 0, Day(day) + CheckedAtHour));
        await project.HandleAsync(new ProjectCatalogueCommand(PassId.New()), TestContext.Current.CancellationToken);
        await projectOperations.HandleAsync(new ProjectApiOperationsCommand(PassId.New()), TestContext.Current.CancellationToken);
    }

    /// <summary>The term is in the private data of the team alone, in no contract of the catalogue.</summary>
    [Given(@"^le terme « (\S+) » n'existe que dans les données privées de (\S+)$")]
    public void TheTermIsOnlyInThePrivateDataOf(string term, string team)
    {
        Assert.Equal("payments-team", team);
        privateTerms.Add(term);
        Assert.All(Directory.GetFiles(Contracts), contract => Assert.DoesNotContain(term, File.ReadAllText(contract), StringComparison.OrdinalIgnoreCase));
    }

    [When(@"^l'agent de Karim, connecté par Karim pour checkout-team en lecture, cherche « ([^»]+) »$")]
    public async Task TheAgentSearches(string text) => await Search(text);

    [When(@"^l'agent de Karim, connecté par Karim pour checkout-team en lecture, cherche « ([^»]+) », puis « ([^»]+) »$")]
    public async Task TheAgentSearchesTwice(string first, string second)
    {
        await Search(first);
        await Search(second);
    }

    [Then(@"^(\S+) est renvoyée avec l'équipe « (\S+) » et la version (\S+)$")]
    public void TheApiIsReturnedWithItsTeamAndVersion(string name, string team, string version)
    {
        var results = Last().Results.Where(result => result.Api.Name.Value == name).ToList();
        Assert.NotEmpty(results);
        Assert.All(results, result => Assert.Equal(
            (team, version),
            (string.Join(", ", result.Owner.Teams.Select(owner => owner.Value)), result.Api.Version.Value)));
    }

    /// <summary>The divergences of each result of the API, none counted, as the card of the portal writes them, and the day they were checked.</summary>
    [Then(@"^ses écarts « (.+) » sont renvoyés avec leur date de vérification, le (\d{4}-\d{2}-\d{2})$")]
    public void ItsDivergencesAreReturnedWithTheirDate(string written, string day)
    {
        Assert.NotEmpty(Last().Results);
        Assert.All(Last().Results, result =>
        {
            var divergences = result.Divergences ?? throw new Xunit.Sdk.XunitException(result.Api.Name.Value + " is returned without its divergences");
            Assert.Equal((0, 0, 0), (divergences.Breaking, divergences.NonBreaking, divergences.Accepted));
            Assert.Equal(Day(day), new DateTimeOffset(divergences.CheckedAt.UtcDateTime.Date, TimeSpan.Zero));
        });
        Assert.Equal(written, MessageBundle.For(Language.French).Text("ui.catalogue.divergences.none"));
    }

    [Then(@"^l'opération (\S+) est citée$")]
    public void TheOperationIsCited(string operation) =>
        Assert.Contains(Last().Results, result => result.Kind == CatalogueSearchResultKind.Operation && result.Operation == operation);

    [Then(@"^la recherche renvoie (\S+)$")]
    public void TheSearchReturns(string name) => Assert.Contains(Last().Results, result => result.Api.Name.Value == name);

    /// <summary>The top bar of the portal calls the same search for Karim: the agent's answer is the one he reads, byte for byte.</summary>
    [Then(@"^la réponse est celle de la barre de recherche du portail pour Karim cherchant « (\S+) »$")]
    public async Task TheAnswerIsThatOfTheTopBar(string text)
    {
        Assert.Equal(text, searched);
        var agent = JsonSerializer.Serialize(Last());
        var portal = await search.HandleAsync(new SearchCatalogueQuery(text), TestContext.Current.CancellationToken);
        Assert.Equal(JsonSerializer.Serialize(portal), agent);
    }

    [Then("^les deux recherches renvoient une liste vide$")]
    public void BothSearchesReturnAnEmptyList()
    {
        Assert.Equal(2, found.Count);
        Assert.All(found, answer => Assert.Equal((0, 0), (answer.Results.Count, answer.Total)));
        Assert.NotEmpty((sources.ImportedApis()));
    }

    [Then(@"^les deux réponses sont identiques, sans rien qui trahisse l'existence du terme « (\S+) »$")]
    public void BothAnswersAreTheSame(string term)
    {
        Assert.Contains(term, privateTerms);
        Assert.Equal(JsonSerializer.Serialize(found[0]), JsonSerializer.Serialize(found[1]));
        Assert.DoesNotContain(term, JsonSerializer.Serialize(found[1]), StringComparison.OrdinalIgnoreCase);
    }

    private async Task Search(string text)
    {
        searched = text;
        found.Add(await search.HandleAsync(new SearchCatalogueQuery(text), TestContext.Current.CancellationToken));
    }

    private CatalogueSearchViewModel Last() => found.Count == 0 ? throw new InvalidOperationException("the agent searched nothing") : found[^1];

    private static DateTimeOffset Day(string day) =>
        DateTimeOffset.ParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
}
