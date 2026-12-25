using Foundry.UnitTest.ApiAssignments;
using Foundry.UnitTest.Authorization;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.TeamSpace;
// Bindings of catalogue-search.feature: the search of the catalogue at the use-case level (EP-001-S05, FR-106, NFR-02).
// A pass of the projection (ProjectCatalogueUseCase, then ProjectApiOperationsUseCase) lists each API and keeps the
// operations its contract describes (ContractOperationsDescriptions, Contract governance); Karim searches the catalogue
// (SearchCatalogueUseCase), one instance for the whole scenario, as the portal keeps it from its start; a result leads to
// the page of its API or of its operation, addressed by the names it carries. By the test placement rules of the repository (AGENTS.md:
// Foundry.UnitTest runs no container), Microcks, the bindings of the instance and the stores of the catalogue are the
// in-memory doubles of CatalogueSources: Microcks holds, for each API imported with a contract, the text of its contract
// from tests/Resources/reference/api-operations. The private dictionary of a team is held beside them in memory: nothing
// the search reaches reads a team space (architecture rule The_catalogue_reaches_no_dictionary_memory_or_decision_journal_of_a_team),
// and the isolation test of Foundry.IntegrationTest holds it in a real team space. The clocks of the passes are fixed;
// the dates are read in UTC.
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
using Foundry.Infrastructure.Messages;
using Reqnroll;

namespace Foundry.UnitTest.Catalogue;

[Binding]
[Scope(Tag = "catalogue-search")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class CatalogueSearchSteps
{
    private const string Day = @"(\d{4}-\d{2}-\d{2})";
    private const string Time = @"(\d{2}:\d{2})";

    private static readonly string Contracts = Path.Combine(AppContext.BaseDirectory, "Catalogue", "reference", "api-operations");

    private static readonly Dictionary<string, CatalogueSearchResultKind> Kinds = new()
    {
        ["API"] = CatalogueSearchResultKind.Api,
        ["opération"] = CatalogueSearchResultKind.Operation,
        ["champ"] = CatalogueSearchResultKind.Field,
    };

    private readonly CatalogueSources sources = new();
    private readonly InstanceClock passClock = new();
    private readonly ProjectCatalogueUseCase project;
    private readonly ProjectApiOperationsUseCase projectOperations;
    private readonly SearchCatalogueUseCase search;
    private readonly Dictionary<TeamSpaceId, string[]> dictionaries = [];
    private CatalogueSearchViewModel? found;
    private CatalogueSearchViewModel? unknown;
    private DateTimeOffset? importedAt;

    public CatalogueSearchSteps()
    {
        var shapes = new YamlContractShapes();
        project = new ProjectCatalogueUseCase(
            new DesignServedApiOwnerships(new OwnedApisOfDesign(new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader(), Assigned.Nothing))),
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
        search = new SearchCatalogueUseCase(sources, sources, SignedInUser.MemberOf());
    }

    [Given(@"^le catalogue liste (\S+), de (\S+), en version (\S+)$")]
    public async Task TheCatalogueListsAnApiOfATeam(string name, string team, string version)
    {
        ImportWithContract(name, version, team);
        await Pass();
    }

    [Given(@"^(\S+) (\S+) déclare les opérations refunds\.create, refunds\.get et refunds\.cancel, ces deux dernières portant le champ refundId$")]
    public async Task AnApiDeclaresTheRefundOperations(string name, string version)
    {
        ImportWithContract(name, version);
        await Pass();
    }

    [Given(@"^le catalogue liste (\S+) (\S+), avec ses opérations refunds\.create, refunds\.get et refunds\.cancel, (\S+) (\S+) et (\S+) (\S+)$")]
    public async Task TheCatalogueListsThreeApis(string name, string version, string second, string secondVersion, string third, string thirdVersion)
    {
        ImportWithContract(name, version);
        ImportWithoutContract(second, secondVersion);
        ImportWithoutContract(third, thirdVersion);
        await Pass();
    }

    [Given(@"^le catalogue liste (\d+) API nommées (\S+)-01 à \S+-(\d+), en version (\S+)$")]
    public async Task TheCatalogueListsNumberedApis(int count, string prefix, int last, string version)
    {
        Assert.Equal(count, last);
        foreach (var number in Enumerable.Range(1, count))
        {
            ImportWithoutContract(prefix + "-" + number.ToString("00", CultureInfo.InvariantCulture), version);
        }

        await Pass();
    }

    /// <summary>The term is in the dictionary of the team alone, in no contract of the catalogue.</summary>
    [Given(@"^le terme « (\S+) » n'existe que dans le dictionnaire privé de (\S+)$")]
    public void TheTermIsOnlyInThePrivateDictionaryOf(string term, string team)
    {
        dictionaries[new TeamSpaceId(team)] = [term];
        Assert.All(Directory.GetFiles(Contracts), contract => Assert.DoesNotContain(term, File.ReadAllText(contract), StringComparison.Ordinal));
    }

    [Given(@"^une passe du catalogue le " + Day + " à " + Time + @" a vu (\S+) (\S+) et Karim a cherché « (.+) »$")]
    public async Task APassSawTheApiAndKarimSearched(string day, string time, string name, string version, string text)
    {
        passClock.Now = At(day, time);
        ImportWithContract(name, version);
        await Pass();
        await Search(text);
    }

    [Given(@"^(\S+) importe dans Microcks le " + Day + " à " + Time + @" (\S+) (\S+), qui ajoute \S+ et retire \S+$")]
    public void TheTeamImportsANewVersion(string team, string day, string time, string name, string version)
    {
        importedAt = At(day, time);
        ImportWithContract(name, version, team, importedAt);
    }

    [When(@"^la passe suivante du projecteur, le " + Day + " à " + Time + @", voit l'import, sans redémarrage du portail$")]
    public async Task TheNextPassSeesTheImport(string day, string time)
    {
        passClock.Now = At(day, time);
        await Pass();
    }

    [When(@"^Karim cherche « (.+) »$")]
    [When(@"^Karim, de \S+, cherche « (.+) »$")]
    public async Task KarimSearches(string text)
    {
        await Search(text);
    }

    /// <summary>Karim searches again, within the 15 minutes after the import that the search allows (Q3).</summary>
    [When(@"^Karim cherche de nouveau « (.+) » le " + Day + " à " + Time + "$")]
    public async Task KarimSearchesAgainAt(string text, string day, string time)
    {
        Assert.InRange(At(day, time) - (importedAt ?? throw new InvalidOperationException("no new version was imported")), TimeSpan.Zero, TimeSpan.FromMinutes(15));
        await Search(text);
    }

    [Then(@"^le résultat « (\S+) » est marqué comme API, avec son équipe (\S+) et sa version (\S+)$")]
    public void TheResultIsAnApiWithItsTeamAndVersion(string name, string team, string version)
    {
        var api = Assert.Single(Found().Results, result => result.Api.Name.Value == name);
        Assert.Equal(
            (CatalogueSearchResultKind.Api, team, version, (string?)null, (string?)null),
            (api.Kind, string.Join(", ", api.Owner.Teams.Select(owner => owner.Value)), api.Api.Version.Value, api.Operation, api.Field));
    }

    /// <summary>The page of an API is addressed by its name alone: the result names the API the catalogue kept, and no operation.</summary>
    [Then(@"^le résultat mène à la page de l'API (\S+)$")]
    public async Task TheResultLeadsToThePageOfTheApi(string name)
    {
        var api = Assert.Single(Found().Results, result => result.Kind == CatalogueSearchResultKind.Api && result.Api.Name.Value == name);
        Assert.Equal((api.Api, (string?)null), ((await Kept(name)).Api.Identity, api.Operation));
    }

    [Then(@"^parmi les résultats, exactement deux sont de type champ : (\S+) dans (\S+) et \S+ dans (\S+), chacun nommant son API (\S+)$")]
    public void ExactlyTwoFieldsAreFound(string field, string first, string second, string api)
    {
        var fields = Found().Results.Where(result => result.Kind == CatalogueSearchResultKind.Field).ToList();
        Assert.Equal(
            [(api, first, field), (api, second, field)],
            fields.Select(result => (result.Api.Name.Value, result.Operation, result.Field)));
    }

    /// <summary>
    /// The page of an operation is addressed by its API and the name its page gives it: each result names the version in
    /// force of its API and an operation the projection kept for it, which holds the field found.
    /// </summary>
    [Then("^chaque résultat mène à la page de son opération$")]
    public async Task EachResultLeadsToThePageOfItsOperation()
    {
        Assert.NotEmpty(Found().Results);
        foreach (var result in Found().Results)
        {
            Assert.Equal((await Kept(result.Api.Name.Value)).Api.Identity, result.Api);
            var operation = Assert.Single((await sources.ReadAsync(result.Api, TestContext.Current.CancellationToken))?.Operations ?? [], described => described.Name == result.Operation);
            Assert.Contains(result.Field, operation.Fields.Select(field => field.Name));
        }
    }

    [Then(@"^les opérations trouvées sont « (.*) » et les champs trouvés « (.*) »$")]
    public void TheOperationsAndFieldsFound(string operations, string fields)
    {
        Assert.Equal(
            List(operations),
            Found().Results.Where(result => result.Kind == CatalogueSearchResultKind.Operation).Select(result => result.Operation));
        Assert.Equal(
            List(fields),
            Found().Results.Where(result => result.Kind == CatalogueSearchResultKind.Field).Select(result => result.Field + " dans " + result.Operation));
        Assert.DoesNotContain(Found().Results, result => result.Kind == CatalogueSearchResultKind.Api);
    }

    [Then("^les résultats viennent dans cet ordre :$")]
    public void TheResultsComeInThisOrder(Table results) =>
        Assert.Equal(
            results.Rows.Select(row => (Kinds[row["type"]], row["nom"], row["API"])),
            Found().Results.Select(result => (result.Kind, result.Field ?? result.Operation ?? result.Api.Name.Value, result.Api.Name.Value)));

    [Then(@"^les (\d+) premiers résultats sont montrés, de (\S+) à (\S+)$")]
    public void TheFirstResultsAreShown(int shown, string first, string last)
    {
        Assert.Equal(shown, Found().Results.Count);
        Assert.Equal((first, last), (Found().Results[0].Api.Name.Value, Found().Results[^1].Api.Name.Value));
    }

    [Then(@"^la réponse annonce (\d+) résultats, avec « (.+) »$")]
    public void TheAnswerAnnouncesTheTotal(int total, string advice)
    {
        Assert.Equal(total, Found().Total);
        Assert.Contains(advice, MessageBundle.For(Language.French).Text("ui.search.more", Found().Results.Count, total), StringComparison.Ordinal);
    }

    [Then(@"^il obtient « (Aucun résultat pour « (\S+) ») »$")]
    public void HeGetsNoResult(string message, string term)
    {
        Assert.Equal((0, 0), (Found().Results.Count, Found().Total));
        Assert.Equal(message, MessageBundle.For(Language.French).Text("ui.search.noneFor", term));
    }

    /// <summary>
    /// The answer to the private term and to a term that exists nowhere are the same, written as the portal sends them;
    /// and the term the dictionary of payments-team holds is not in the answer.
    /// </summary>
    [Then(@"^la réponse est la même que pour le terme inexistant « (\S+) », sans rien qui trahisse l'existence du terme$")]
    public async Task TheAnswerIsTheSameAsForAnUnknownTerm(string nowhere)
    {
        var answered = found;
        await Search(nowhere);
        unknown = found;
        var term = Assert.Single(dictionaries.Values.SelectMany(terms => terms));
        Assert.Equal(JsonSerializer.Serialize(unknown), JsonSerializer.Serialize(answered));
        Assert.DoesNotContain(term, JsonSerializer.Serialize(answered), StringComparison.Ordinal);
        Assert.NotEmpty((await sources.ReadAsync(TestContext.Current.CancellationToken))?.Entries ?? throw new InvalidOperationException("no pass kept the catalogue"));
    }

    [Then(@"^(\S+) ressort, dans (\S+) (\S+)$")]
    public void TheOperationIsFound(string operation, string name, string version)
    {
        var result = Assert.Single(Found().Results, result => result.Kind == CatalogueSearchResultKind.Operation && result.Operation == operation);
        Assert.Equal((name, version), (result.Api.Name.Value, result.Api.Version.Value));
    }

    [Then(@"^(\S+) ne ressort plus$")]
    public void TheOperationIsNoLongerFound(string operation)
    {
        Assert.NotEmpty(Found().Results);
        Assert.DoesNotContain(Found().Results, result => result.Operation == operation);
    }

    /// <summary>An API Microcks imported with its contract: of the team named, bound to the repository of its importer, else common.</summary>
    private void ImportWithContract(string name, string version, string? team = null, DateTimeOffset? importedAt = null)
    {
        var api = ApiIdentity.Of(name, version);
        RepositoryName[] importers = team is null ? [] : [new RepositoryName(Forge.GitHub, team + "/" + name)];
        if (team is not null)
        {
            sources.Bind(new TeamBinding(new TeamSpaceId(team), new RepositoryScope(Forge.GitHub, team + "/" + name)));
        }

        sources.ImportApi(new ImportedApi(api, importers, []) { ImportedAt = importedAt });
        var contract = $"{name}-{version}.yaml";
        sources.Hold(api, new ContractDocument(contract, File.ReadAllText(Path.Combine(Contracts, contract))));
    }

    /// <summary>An API Microcks imported without a contract the projection can describe: a common API, its name alone.</summary>
    private void ImportWithoutContract(string name, string version) => sources.ImportApi(new ImportedApi(ApiIdentity.Of(name, version), [], []));

    private async Task Pass()
    {
        await project.HandleAsync(new ProjectCatalogueCommand(PassId.New()), TestContext.Current.CancellationToken);
        await projectOperations.HandleAsync(new ProjectApiOperationsCommand(PassId.New()), TestContext.Current.CancellationToken);
    }

    private async Task Search(string text)
    {
        found = (await search.HandleAsync(new SearchCatalogueQuery(text), TestContext.Current.CancellationToken));
    }

    /// <summary>The entry of this name in the catalogue the last pass kept.</summary>
    private async Task<CatalogueEntry> Kept(string name) =>
        (await sources.ReadAsync(TestContext.Current.CancellationToken))?.Entries.Named(new ApiName(name)) ?? throw new InvalidOperationException(name + " is not in the catalogue");

    private CatalogueSearchViewModel Found() => found ?? throw new InvalidOperationException("Karim searched nothing");

    private static string[] List(string written) => written.Length == 0 ? [] : written.Split(", ");

    private static DateTimeOffset At(string day, string time) =>
        DateTimeOffset.ParseExact(day + " " + time, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
}
