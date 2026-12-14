using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
// Bindings of catalogue-without-contract.feature: the APIs without contract at the use-case level (EP-001-S15, FR-107,
// FR-101, NFR-02). The contracts proposed from traffic are the documents of
// tests/Resources/reference/catalogue-without- contract, one folder per team space as the store of the decisions keeps
// them; each scenario copies those it names into a folder of its own, read by the real store
// (FileProposedContractStore) through the published query of Proposal and decision (ProposedApiList, the published
// query IProposedApis) and the adapter of the catalogue (ProposedApisOfTeamSpaces). A pass of the projection
// (ProjectCatalogueUseCase) reads them beside the APIs of the in-memory Microcks of CatalogueSources and keeps the
// catalogue; Karim reads it (ReadCatalogueUseCase, ReadProposedContractUseCase). The dates are read in UTC.
using Foundry.UnitTest.NominalExamples;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using Foundry.Application.Catalogue;
using Foundry.Application.Shared.Contract;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Proposal;
using Reqnroll;

namespace Foundry.UnitTest.Catalogue;

[Binding]
[Scope(Tag = "catalogue-without-contract")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class CatalogueWithoutContractSteps : IDisposable
{
    /// <summary>The team space whose store keeps the proposed contract of each API without contract of the scenarios.</summary>
    private static readonly Dictionary<string, string> TeamOf = new(StringComparer.Ordinal)
    {
        ["loyalty-points"] = "loyalty-team",
        ["stock-sync"] = "logistics-team",
        ["label-printer"] = "labelling-team",
    };

    /// <summary>The names a shape may show: no value, no count of calls, no reason, no reviewer.</summary>
    private static readonly HashSet<string> ShapeNames = new(StringComparer.Ordinal)
    {
        "Api", "Name", "Value", "Version", "Owner", "Teams", "Knowledge", "Proposal", "State", "At", "Operations", "Method", "Path", "Fields",
        "Place", "Required", "Types",
    };

    private readonly string decisions = Directory.CreateTempSubdirectory("foundry-proposed-apis-").FullName;
    private readonly CatalogueSources sources = new();
    private readonly List<string> withContract = [];
    private readonly ProjectCatalogueUseCase project;
    private readonly ReadCatalogueUseCase read;
    private readonly ReadProposedContractUseCase readProposed;
    private CatalogueViewModel? opened;

    public CatalogueWithoutContractSteps()
    {
        var shapes = new YamlContractShapes();
        var store = new FileProposedContractStore(decisions);
        project = new ProjectCatalogueUseCase(
            new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader()),
            new RestApiIndicators(
                new ContractGovernanceAudits(new ImportedContractAudits(
                    new DesignImportedContractTexts(new ImportedContractTextsOfDesign(sources)), new YamlContractOutlines(),
                        new TeamAuditRuleChoices(new TeamSpaceAuditRules(sources)))),
                new ProposedVersionSourcesReader(
                    sources,
                    new ContractGovernanceVersions(new ContractIdentities(shapes)),
                    new TestDesignImportedContracts(new RetrieveImportedContractUseCase(sources)),
                    new ContractGovernanceCompatibility(new ContractCompatibilities(shapes))),
                sources),
            sources,
            new PassClock(),
            new ProposedApisOfTeamSpaces(new ProposedApiList(store, store)));
        read = new ReadCatalogueUseCase(sources, new StalenessThreshold(TimeSpan.FromDays(7)), new PassClock());
        readProposed = new ReadProposedContractUseCase(sources);
    }

    public void Dispose() => Directory.Delete(decisions, recursive: true);

    [Given(@"^loyalty-points, vue dans le trafic de recette, sans contrat, dont l'équipe fidélité \((\S+)\) a reçu le contrat proposé (\S+), en revue depuis le (\d{4}-\d{2}-\d{2})$")]
    public void LoyaltyPointsHasAProposedContractInReview(string team, string version, string day)
    {
        var proposed = Propose("loyalty-points");
        Assert.Equal(team, proposed.GetProperty("teamSpace").GetString());
        Assert.Contains("version: " + version, proposed.GetProperty("document").GetString(), StringComparison.Ordinal);
        Assert.StartsWith(day, proposed.GetProperty("proposedAt").GetString(), StringComparison.Ordinal);
        Assert.False(proposed.TryGetProperty("ruling", out _), "in review: no decision yet");
    }

    [Given(@"^un catalogue de 42 API dont (\S+), (\S+) et (\S+) sont sans contrat$")]
    public void ACatalogueOf42Apis(string first, string second, string third)
    {
        foreach (var name in new[] { first, second, third })
        {
            Propose(name);
        }
        ImportApisWithContract(39);
    }

    [Given(@"^loyalty-points a un contrat proposé en revue, stock-sync un contrat proposé accepté le (\d{4}-\d{2}-\d{2}) que rien n'a encore publié, label-printer un contrat proposé rejeté, et (\d+) API ont un contrat$")]
    public void ProposedContractsInReviewAcceptedAndRejected(string acceptedOn, int count)
    {
        Assert.False(Propose("loyalty-points").TryGetProperty("ruling", out _), "loyalty-points in review");
        var accepted = Propose("stock-sync").GetProperty("ruling");
        Assert.Equal("ACCEPTED", accepted.GetProperty("decision").GetString());
        Assert.StartsWith(acceptedOn, accepted.GetProperty("decidedAt").GetString(), StringComparison.Ordinal);
        Assert.Equal("REJECTED", Propose("label-printer").GetProperty("ruling").GetProperty("decision").GetString());
        ImportApisWithContract(count);
    }

    [Given(@"^le contrat proposé de label-printer rejeté le (\d{4}-\d{2}-\d{2}) par l'équipe étiquetage \((\S+)\) avec la raison « ([^»]+) »$")]
    public void LabelPrinterRejectedWithAReason(string day, string team, string reason)
    {
        var proposed = Propose("label-printer");
        Assert.Equal(team, proposed.GetProperty("teamSpace").GetString());
        var ruling = proposed.GetProperty("ruling");
        Assert.Equal("REJECTED", ruling.GetProperty("decision").GetString());
        Assert.Equal(reason, ruling.GetProperty("reason").GetString());
        Assert.StartsWith(day, ruling.GetProperty("decidedAt").GetString(), StringComparison.Ordinal);
    }

    [Given(@"^une passe du catalogue faite après (?:cette proposition|ces propositions|ce rejet)$")]
    public Task APassOfTheCatalogue() => project.HandleAsync(new ProjectCatalogueCommand(), TestContext.Current.CancellationToken);

    [When(@"^Karim ouvre le catalogue$")]
    [When(@"^Karim, de checkout-team, regarde la carte label-printer$")]
    public async Task KarimOpensTheCatalogue()
    {
        opened = (await Read(null));
    }

    [When(@"^Karim choisit le filtre d'état « (sans contrat|contrat proposé) »$")]
    public async Task KarimChoosesTheState(string state)
    {

        opened = (await Read(state == "sans contrat" ? ContractState.WithoutContract : ContractState.Proposed));
    }

    [Then(@"^la carte (\S+) porte l'équipe (\S+) et l'état « sans contrat »$")]
    public void TheCardBearsItsTeamWithoutContract(string name, string team)
    {
        var card = Card(name);
        Assert.Equal([team], card.Owner.Teams.Select(owner => owner.Value));
        Assert.False(card.Owner.IsUnknown(), "the team that received the proposal, never an unknown owner");
        Assert.NotNull(card.Proposal);
        Assert.Null(card.ImportedAt);
    }

    [Then(@"^elle porte « contrat proposé : en revue » daté du (\d{4}-\d{2}-\d{2})$")]
    public void ItBearsTheProposedContractInReview(string day) =>
        Assert.Equal((ProposalReviewState.InReview, day), Review(Card("loyalty-points")));

    [Then(@"^elle mène au contrat proposé (\S+), marqué comme proposé et non vérifié, qui montre ces opérations, champs et types :$")]
    public async Task ItLeadsToTheProposedContract(string version, DataTable shape)
    {
        var contract = (await Proposed("loyalty-points"));
        Assert.Equal(ApiIdentity.Of("loyalty-points", version), contract.Api);
        Assert.Equal((ProposalReviewState.InReview, "2026-12-04"), Review(contract.Proposal));
        Assert.Equal(
            shape.Rows.Select(row => (row["opération"], row["emplacement"], row["champ"], row["requis"] == "oui", row["types"])).ToList(),
            contract.Operations.SelectMany(operation => operation.Fields.Select(field =>
                (operation.Method + " " + operation.Path, field.Place, field.Path, field.Required, string.Join(", ", field.Types)))).ToList());
    }

    [Then(@"^le contrat proposé ne montre aucune valeur d'exemple tirée du trafic$")]
    public async Task TheProposedContractShowsNoValueOfTheTraffic()
    {
        var contract = (await Proposed("loyalty-points"));
        Assert.NotEmpty(contract.Operations);
        Assert.All(Names(JsonSerializer.SerializeToElement(contract)), name => Assert.Contains(name, ShapeNames));
    }

    [Then(@"^le catalogue montre (\S+), (\S+) et (\S+), et elles seules$")]
    public void TheCatalogueShowsThree(string first, string second, string third) =>
        Assert.Equal(new[] { first, second, third }.Order(StringComparer.Ordinal), Listed().Order(StringComparer.Ordinal));

    [Then(@"^le catalogue montre (\S+) et (\S+), et elles seules$")]
    public void TheCatalogueShowsTwo(string first, string second) =>
        Assert.Equal(new[] { first, second }.Order(StringComparer.Ordinal), Listed().Order(StringComparer.Ordinal));

    [Then(@"^(\S+), au contrat proposé rejeté, n'y figure pas$")]
    public void TheRejectedApiIsNotShown(string name) => Assert.DoesNotContain(name, Listed());

    [Then(@"^il ne montre aucune des (\d+) API avec contrat$")]
    public void NoApiWithAContractIsShown(int count)
    {
        Assert.Equal(count, withContract.Count);
        Assert.Empty(Listed().Intersect(withContract));
    }

    [Then(@"^la carte porte « sans contrat » et « contrat proposé : rejeté » daté du (\d{4}-\d{2}-\d{2})$")]
    public void TheCardBearsTheRejection(string day)
    {
        var card = Card("label-printer");
        Assert.Null(card.ImportedAt);
        Assert.Equal((ProposalReviewState.Rejected, day), Review(card));
    }

    [Then(@"^la raison du rejet n'apparaît ni sur la carte, ni dans la réponse du catalogue, ni sur la page du contrat proposé$")]
    public async Task TheReasonOfTheRejectionAppearsNowhere()
    {
        const string Reason = "nom de dépôt interne visible dans les exemples";
        Assert.NotNull(Card("label-printer").Proposal);
        Assert.NotEmpty((await Proposed("label-printer")).Operations);
        Assert.DoesNotContain(Reason, JsonSerializer.Serialize(Opened(), Unescaped), StringComparison.Ordinal);
        Assert.DoesNotContain(Reason, JsonSerializer.Serialize((await Proposed("label-printer")), Unescaped), StringComparison.Ordinal);
    }

    private static readonly JsonSerializerOptions Unescaped = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>Copies the proposed contract of this API, as its team space keeps it, into the folder of the scenario, and answers it.</summary>
    private JsonElement Propose(string api)
    {
        var team = TeamOf[api];
        var from = Path.Combine(AppContext.BaseDirectory, "Catalogue", "reference", "catalogue-without-contract", team, "proposed-contracts");
        var to = Directory.CreateDirectory(Path.Combine(decisions, team, "proposed-contracts")).FullName;
        var document = Assert.Single(Directory.GetFiles(from, "*.json"));
        File.Copy(document, Path.Combine(to, Path.GetFileName(document)));
        using var proposed = JsonDocument.Parse(File.ReadAllText(document));
        Assert.Equal(api, proposed.RootElement.GetProperty("flow").GetString());
        return proposed.RootElement.Clone();
    }

    /// <summary>That many APIs with a contract, imported into Microcks by no bound repository.</summary>
    private void ImportApisWithContract(int count)
    {
        for (var rank = 1; rank <= count; rank++)
        {
            var name = "api-" + rank.ToString("00", CultureInfo.InvariantCulture);
            withContract.Add(name);
            sources.ImportApi(new ImportedApi(ApiIdentity.Of(name, "1.0.0"), [], []) { ImportedAt = PassClock.Now.AddDays(-30) });
        }
    }

    private async Task<CatalogueViewModel> Read(ContractState? state) =>
        await read.HandleAsync(new ReadCatalogueQuery(new CatalogueFilter(CatalogueScope.All, null), state), TestContext.Current.CancellationToken);

    private async Task<ProposedApiContractViewModel> Proposed(string name) => (await readProposed.HandleAsync(new ReadProposedContractQuery(new ApiName(name)), TestContext.Current.CancellationToken));

    private CatalogueViewModel Opened() => opened ?? throw new InvalidOperationException("Karim has not opened the catalogue");

    private List<string> Listed() => [.. Opened().Apis.Select(api => api.Api.Name.Value)];

    private CatalogueApiViewModel Card(string name) => Assert.Single(Opened().Apis, api => api.Api.Name.Value == name);

    private static (ProposalReviewState, string)? Review(CatalogueApiViewModel card) => Review(card.Proposal);

    private static (ProposalReviewState, string)? Review(CatalogueProposalViewModel? proposal) =>
        proposal is null ? null : (proposal.State, proposal.At.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

    /// <summary>Every property name of a JSON answer.</summary>
    private static List<string> Names(JsonElement node) => node.ValueKind switch
    {
        JsonValueKind.Object => [.. node.EnumerateObject().SelectMany(property => (List<string>)[property.Name, .. Names(property.Value)])],
        JsonValueKind.Array => [.. node.EnumerateArray().SelectMany(Names)],
        _ => [],
    };
}
