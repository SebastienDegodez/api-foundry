using Foundry.UnitTest.AgentCards;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.Stores;
using Foundry.Infrastructure.TeamContext;
using Foundry.Toolkit.Messages;
using Foundry.UnitTest.ApiOwnerships;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamSpace;
using Reqnroll;

// Bindings of apis-without-owner.feature (A4.2, A5.2) at the use-case level: a pass kept api-stock with all it holds of it
// (StockApi) in the real file store; the attached repositories, the assignments and the visibilities are the real file journals,
// read by the adapters the host wires (CatalogueOwnedNow, VisibleKeptCatalogue, OwnedApis). Microcks holds the same APIs in memory.
namespace Foundry.UnitTest.ApisWithoutOwner;

[Binding]
[Scope(Tag = "apis-without-owner")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ApisWithoutOwnerSteps : IDisposable, IMicrocksContractsGateway
{
    private const string Day = @"(\d{4}-\d{2}-\d{2})";
    private const string Import = @"^(\S+) (\d\S+), REST, importée le " + Day + @" (sans dépôt rattaché|de \S+)";
    private static readonly Uri Microcks = new("https://microcks.acme.internal");
    private static readonly MessageBundle French = MessageBundle.For(Language.French);

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-apis-without-owner-").FullName;
    private readonly InstanceClock clock = new() { Now = new DateTimeOffset(2026, 12, 25, 9, 0, 0, TimeSpan.Zero) };
    private readonly Dictionary<ApiName, CatalogueEntry> entries = [];
    private readonly InMemoryContractReader contracts = new();
    private readonly InMemoryProposalRepository proposals = new();
    private readonly StockOperations operations = new();
    private RepositoryJournal repositories = null!;
    private CatalogueViewModel catalogue = null!;
    private ApiOperationViewModel page = null!;
    private Exception? refusal;
    private string markdown = string.Empty;
    private string index = string.Empty;

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Given(@"^les espaces (\S+) et (\S+)$")]
    public void Spaces(string first, string second) => Assert.NotEqual(first, second);

    [Given(@"^(\S+), rattaché à (\S+) par les réglages de l'instance$")]
    public void Attached(string repository, string space) =>
        repositories = new RepositoryJournal(new FileRepositoryLines(directory), ConfiguredTeamBindings.Of($"{space}={repository}", null), _ => { });

    [Given(Import + "$")]
    public Task Imported(string name, string version, string day, string source) => PassAsync(name, version, day, source, false);

    [Given(Import + @", avec 6 opérations, un audit, des écarts et des exemples$")]
    public Task ImportedWithItsDetail(string name, string version, string day, string source) => PassAsync(name, version, day, source, true);

    [Given(@"^(\S+) est privée$")]
    public Task Private(string api) => new FileVisibilityJournal(directory).RecordAsync(new ApiName(api), new VisibilityDecisionId(Guid.NewGuid()), new VisibilityDecision(
        new VisibilityChange(ApiVisibility.Internal, ApiVisibility.Private), new VisibilityTrace(new VisibilityDecider("Claire", new TeamSpaceId("checkout")), clock.Now)), Token);

    [Given(@"^une ligne du journal (des affectations|des dépôts) que rien ne permet de lire$")]
    public async Task Damaged(string journal)
    {
        Directory.CreateDirectory(Path.Combine(directory, ".access"));
        await File.AppendAllTextAsync(Path.Combine(directory, ".access", journal == "des dépôts" ? "repositories.jsonl" : "api-assignments.jsonl"), """{"id":"7","step":"claimed"}""" + "\n", Token);
    }

    [When(@"^Karim, membre de (\S+), ouvre le catalogue$")]
    public async Task OpensTheCatalogue(string space) => catalogue = await CatalogueOf(SignedInUser.MemberOf(space));

    [When(@"^(.+) ouvre la page d'(\S+)$")]
    public async Task OpensThePage(string person, string api) => page = await PageOf(api, null, Described(person));

    [When(@"^Karim, membre de (\S+), propose des exemples d'(\S+)$")]
    public async Task ProposesExamples(string space, string api) =>
        refusal = await Record.ExceptionAsync(() => Proposing().HandleAsync(new ProposeImportedApiExamplesQuery("stock", new TeamSpaceId(space), Identity(api), []), Token).SubmittedIn(proposals, Token));

    [When(@"^Nadia affecte (\S+) à (\S+)$")]
    public Task Assigns(string api, string space) => repositories.Assignments.RecordAsync(new ApiAssignmentDecisionId(Guid.NewGuid()),
        (held, _) => Task.FromResult(held.Assign(new ApiAssignment(new ApiName(api), new TeamSpaceId(space)), [], PartnersRead.None, new ApiAssignmentTrace("Nadia", clock.Now))), Token);

    [When(@"^Karim, membre de (\S+), lit le Markdown d'(\S+) et l'index du catalogue$")]
    public async Task ReadsTheMarkdown(string space, string api)
    {
        var karim = SignedInUser.MemberOf(space);
        var listed = await CatalogueOf(karim);
        var wording = new MessagesOperationContextWording();
        index = new WriteCatalogueIndexUseCase(wording).Handle(new WriteCatalogueIndexQuery(listed, Language.French));
        markdown = new WriteApiContextUseCase(wording).Handle(new WriteApiContextQuery(listed, await PageOf(api, null, karim), Language.French));
    }

    [Then(@"^la carte d'(\S+) porte « (.+) »$")]
    public void TheCardSays(string api, string facts)
    {
        var card = Card(api);
        Assert.Equal(facts, Facts(card.Api, card.Protocol, card.ImportedAt, card.Owner));
    }

    [Then(@"^elle ne porte ni description, ni audit, ni écart, ni nombre d'exemples$")]
    public void TheCardSaysNoMore()
    {
        var card = Assert.Single(catalogue.Apis);
        Assert.Equal(new CatalogueApiViewModel(card.Api, card.Owner, card.Protocol, card.ImportedAt, new CatalogueAuditViewModel(null, null, null, null)), card);
    }

    [Then(@"^le panneau des changements et le bloc de fiabilité ne comptent rien d'(\S+)$")]
    public void ThePanelsCountNothing(string api)
    {
        Assert.Equal(new ApiName(api), Assert.Single(catalogue.Apis).Api.Name);
        Assert.Empty(catalogue.RecentChanges);
        Assert.Empty(catalogue.RecentDivergences);
        Assert.Equal(new CatalogueReliabilityViewModel(new(0, 0), 0, new(0, 1)), catalogue.Reliability);
    }

    [Then(@"^la page donne « (.+) »$")]
    public void ThePageSays(string facts) => Assert.Equal(facts, Facts(page.Api, page.Protocol, page.ImportedAt, page.Owner));

    [Then(@"^elle ne donne ni opération, ni trafic, ni exemple, ni audit, ni écart, ni adresse de mock$")]
    public void ThePageSaysNoMore()
    {
        Assert.Empty(page.Operations);
        Assert.Empty(page.Examples);
        Assert.Equal((null, null, null, null, false, null), (page.Operation, page.Traffic, page.Audit, page.MockAddress, page.Stale, page.VerifiedAt));
        Assert.Equal((ApiDivergencesViewModel.NotObserved, null), (page.Divergences, page.Repository));
    }

    [Then(@"^la page de l'opération (\S+) d'(\S+) est refusée : « (.+) »$")]
    public async Task TheOperationIsRefused(string operation, string api, string message)
    {
        refusal = await Record.ExceptionAsync(() => PageOf(api, operation, SignedInUser.MemberOf("checkout")));
        Reads(message);
    }

    [Then(@"^il lit « (.+) »$")]
    public void Reads(string message)
    {
        var refused = Assert.IsType<ApiWithoutOwnerException>(refusal);
        Assert.Equal(message, French.Text(refused.Message, refused.Api.Value));
    }

    [Then(@"^aucune proposition n'est créée dans (\S+)$")]
    public void NoProposal(string space) => Assert.Empty(proposals.AllIn(new TeamSpaceId(space)));

    [Then(@"^Claire, membre de (\S+) seulement, voit les (\d+) opérations d'(\S+)$")]
    public async Task SeesTheOperations(string space, int count, string api) => Assert.Equal(count, (await PageOf(api, null, SignedInUser.MemberOf(space))).Operations.Count);

    [Then(@"^la page montre les (\d+) opérations d'(\S+), de (\S+)$")]
    public void ThePageShowsTheOperations(int count, string api, string space) =>
        Assert.Equal((count, api, ApiOwner.Of([new TeamSpaceId(space)])), (page.Operations.Count, page.Api.Name.Value, page.Owner));

    [Then(@"^la page montre les (\d+) opérations d'(\S+), de propriétaire inconnu$")]
    public void ThePageShowsTheOperationsOfAnUnknownOwner(int count, string api) =>
        Assert.Equal((count, api, ApiOwner.Unknown()), (page.Operations.Count, page.Api.Name.Value, page.Owner));

    [Then(@"^Karim, membre de (\S+), ne propose rien pour (\S+), ni par son nom, ni avec son contrat, car (\S+)$")]
    public async Task ProposesNothing(string space, string api, string reason)
    {
        await ProposesExamples(space, api);
        Assert.Equal(reason, refusal?.Message);
        Assert.Equal(reason, (await Record.ExceptionAsync(() => ChangeAsync(space, api)))?.Message);
        Assert.Equal(reason, (await Record.ExceptionAsync(() => Owned().RequireChangeOfAsync(new TeamSpaceId(space), new ContractDocument(api + ".yaml", "openapi: 3.0.3"), Token).AsTask()))?.Message);
        NoProposal(space);
    }

    [Then(@"^Karim, membre de (\S+), peut modifier (\S+)$")]
    public async Task Changes(string space, string api) => await ChangeAsync(space, api);

    [Then(@"^Claire, membre de (\S+), ne peut pas modifier (\S+) car elle appartient à (\S+)$")]
    public async Task ChangesNot(string space, string api, string owner)
    {
        var refused = await Assert.ThrowsAsync<ApiOwnedByAnotherTeamException>(() => ChangeAsync(space, api));
        Assert.Equal([new TeamSpaceId(owner)], refused.Owner.Teams);
    }

    [Then(@"^(?:Karim|Claire), membre de (\S+), trouve (\S+) en cherchant « (.+) »$")]
    public async Task Finds(string space, string api, string text) => Assert.Equal(api, Assert.Single((await SearchAsync(space, text)).Results).Api.Name.Value);

    [Then(@"^Karim, membre de (\S+), ne trouve rien en cherchant « (.+) »$")]
    public async Task FindsNothing(string space, string text)
    {
        var found = await SearchAsync(space, text);
        Assert.Empty(found.Results);
        Assert.Equal(0, found.Total);
    }

    [Then(@"^Karim, membre de (\S+), trouve la carte d'(\S+) en cherchant « (.+) »$")]
    public async Task FindsTheCard(string space, string api, string text)
    {
        var found = Assert.Single((await SearchAsync(space, text)).Results);
        Assert.Equal(new CatalogueSearchResultViewModel(CatalogueSearchResultKind.Api, Identity(api), ApiOwner.Common(), null, null)
        {
            Protocol = "REST",
            ImportedAt = entries[new ApiName(api)].Import.Date.At,
        }, found);
    }

    [Then(@"^l'index porte « (.+) · importée le " + Day + " »$")]
    public void TheIndexSays(string facts, string day) => Assert.EndsWith($"): {facts} · importée le {day} à 00:00 UTC", Assert.Single(index.Split('\n'), line => line.StartsWith("- [api-stock](", StringComparison.Ordinal)), StringComparison.Ordinal);

    [Then(@"^le Markdown porte ces quatre faits, et ni opération, ni audit, ni adresse de mock$")]
    public void TheMarkdownSaysNoMore()
    {
        Assert.Contains("api-stock\nSans propriétaire · version 1.4.0\n", markdown, StringComparison.Ordinal);
        Assert.EndsWith($"Protocole : REST\n\nimportée le 2026-12-10 à 00:00 UTC\n", markdown, StringComparison.Ordinal);
        Assert.DoesNotContain("stock.", markdown, StringComparison.Ordinal);
    }

    [Then(@"^le catalogue ne montre pas (\S+)$")]
    public void NotListed(string api) => Assert.DoesNotContain(catalogue.Apis, card => card.Api.Name.Value == api);

    [Then(@"^la page d'(\S+) répond à Karim, membre de (\S+), comme pour une API inconnue$")]
    public async Task Unknown(string api, string space) => await Assert.ThrowsAsync<ApiNotInCatalogueException>(() => PageOf(api, null, SignedInUser.MemberOf(space)));

    ValueTask<ContractDocument?> IMicrocksContractsGateway.ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) => new(new ContractDocument(api.Name.Value + ".yaml", "openapi: 3.0.3"));

    ValueTask<IReadOnlyList<ImportedApi>> IMicrocksContractsGateway.ImportedApisAsync(CancellationToken cancellationToken) =>
        new([.. entries.Values.Select(entry => new ImportedApi(entry.Api.Identity, [.. entry.Import.Origin.Importers!.Read], []))]);

    ValueTask<IReadOnlyList<ImportedApi>> IMicrocksContractsGateway.ServedApisAsync(CancellationToken cancellationToken) => ((IMicrocksContractsGateway)this).ImportedApisAsync(cancellationToken);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static SignedInUser Described(string person) =>
        person.EndsWith("administre l'instance", StringComparison.Ordinal) ? SignedInUser.Administrator() : SignedInUser.MemberOf(person.TrimEnd(',').Split(' ')[^1]);

    private static string Facts(ApiIdentity api, string protocol, DateTimeOffset? importedAt, ApiOwner owner) =>
        string.Join(" · ", api.Name.Value, protocol, api.Version.Value, $"importée le {importedAt:yyyy-MM-dd}", owner.IsCommon() ? French.Text("ui.catalogue.owner.common") : owner.Teams[0].Value);

    private ApiIdentity Identity(string api) => entries[new ApiName(api)].Api.Identity;

    private CatalogueApiViewModel Card(string api) => Assert.Single(catalogue.Apis, card => card.Api.Name.Value == api);

    private Task PassAsync(string name, string version, string day, string source, bool detailed)
    {
        var api = new ServedApi(ApiIdentity.Of(name, version), ApiProtocol.Rest);
        var reading = new ImportingRepositories([new RepositoryName(Forge.GitHub, source.StartsWith("de ", StringComparison.Ordinal) ? source[3..] : "acme/" + name)], []);
        var import = new ApiImport(ApiOwner.Common(), new ImportOrigin(new ImportDate(DateTimeOffset.ParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal)), new ImportRepositories(null, reading)));
        entries[new ApiName(name)] = detailed ? StockApi.Detailed(api, import) : new CatalogueEntry(api, import);
        contracts.Prepare(name + ".yaml", ContractMother.RestContract($"{name} {version}", [new Foundry.Domain.SharedKernel.OperationKey("GET /stock")]));
        return new FileCatalogueStore(directory).WriteAsync(
            InternalCatalogue.Of(CatalogueEntries.Of(entries.Values, []), new CataloguePass(clock.Now, detailed ? VersionComparisons.Of([StockApi.ProposedBreaking()]) : VersionComparisons.None)), Token);
    }

    private VisibleKeptCatalogue Kept() => new(new CatalogueOwnedNow(new FileCatalogueStore(directory), new TeamSpaceRepositoryOwners(repositories)), new FileVisibilityJournal(directory));

    private OwnedApis Owned() => new(this, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(repositories)), contracts);

    private Task<CatalogueViewModel> CatalogueOf(SignedInUser person) =>
        new ReadCatalogueUseCase(Kept(), operations, new StalenessThreshold(TimeSpan.FromDays(7)), clock, person).HandleAsync(new ReadCatalogueQuery(CatalogueScopeChoice.All, null), Token);

    private Task<ApiOperationViewModel> PageOf(string api, string? operation, SignedInUser person) =>
        new ReadApiOperationUseCase(Kept(), operations, new CatalogueFreshness(new StalenessThreshold(TimeSpan.FromDays(7)), clock), Microcks, person).HandleAsync(new ReadApiOperationQuery(new ApiName(api), operation), Token);

    private Task<CatalogueSearchViewModel> SearchAsync(string space, string text) => new SearchCatalogueUseCase(Kept(), SearchedIn.Of(operations), NoAgentCards.Instance, new AgentCardReader(), SignedInUser.MemberOf(space)).HandleAsync(new SearchCatalogueQuery(text), Token);

    private async Task ChangeAsync(string space, string api) =>
        Assert.NotNull(await new RetrieveChangeableImportedContractUseCase(Owned(), this, new NoHiddenApis(), Contributor.OfTheTeam).RetrieveAsync(new TeamSpaceId(space), Identity(api), Token));

    private ProposeImportedApiExamplesUseCase Proposing()
    {
        var owners = new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(repositories));
        return new(new ExampleGenerationSourceReader(
            new ExampleGenerationReads(new TeamGenerationSettings(new TeamSpaceSettings(new InMemoryTeamFolder(), new NoTeamAiChoices())), contracts, null!, new SeededDrawSource(), AlgorithmCatalog.Of([])),
            new ExampleOwnershipReads(Owned(), owners, new UnreadTeamRepositoryReads(), new UnreadRepositoryContracts(), this),
            new UnreadScenarioLinks()), new NoGapAnswers(), new NoHiddenApis(), Contributor.OfTheTeam);
    }

    private sealed class StockOperations : IKeptApiOperationsGateway
    {
        private static readonly DateTimeOffset Counted = new(2026, 12, 12, 8, 0, 0, TimeSpan.Zero);

        public Task<CatalogueOperationDescription?> ReadAsync(ApiIdentity api, CancellationToken cancellationToken) => Task.FromResult<CatalogueOperationDescription?>(StockApi.Operations());

        public Task<OperationsTraffic?> TrafficOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            Task.FromResult<OperationsTraffic?>(new OperationsTraffic(Counted, [new OperationTraffic("POST /stock/reservations", 12, [])]));

        public Task<IReadOnlyList<ImportedExampleRequest>> ExampleRequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<ImportedExampleRequest>>([]);

        public Task<IReadOnlyList<CatalogueAnswer>> AnswersOfAsync(ApiIdentity api, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<CatalogueAnswer>>([]);
    }
}
