using System.Diagnostics.CodeAnalysis;
using Foundry.Application.Catalogue;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.Stores;
using Foundry.Infrastructure.TeamContext;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.PartnerChanges;
using Foundry.UnitTest.Visibility;
using Reqnroll;

// Bindings of outside-without-owner.feature (A4.2, NFR-P07) at the use-case level: what a partner and a person who did not sign in read
// of an API that loses its owner between two passes. Every store and journal is the real one of the files, in a temporary directory;
// the views are read through the adapters the host wires (PartnerViewsOfOwnedApis, PublicViewOfOwnedApis over CatalogueOwnedNow).
// « une passe du catalogue » writes the internal view, then the views of the partners and the « public » one, as the host does.
namespace Foundry.UnitTest.ApisWithoutOwner;

[Binding]
[Scope(Tag = "outside-without-owner")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class OutsideWithoutOwnerSteps : IDisposable
{
    private const string Unknown = "api-inconnue";
    private static readonly PartnerCompany Lumen = new(new PartnerCompanyId("lumen-bank"), "Lumen Bank");
    private static readonly PartnerUser Lea = PartnerUser.Of("lumen-bank");
    private static readonly DateTimeOffset Pass = new(2026, 12, 25, 9, 0, 0, TimeSpan.Zero);

    private readonly string directory = Directory.CreateTempSubdirectory("foundry-outside-without-owner-").FullName;
    private readonly List<(CatalogueEntry Entry, VersionComparison Proposed)> imported = [];
    private RepositoryJournal repositories = null!;

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Given(@"^les espaces (\S+) et (\S+)$")]
    public void Spaces(string first, string second) => Assert.NotEqual(first, second);

    [Given(@"^(\S+), rattaché à (\S+) par les réglages de l'instance$")]
    public void Attached(string repository, string space) =>
        repositories = new RepositoryJournal(new FileRepositoryLines(directory), ConfiguredTeamBindings.Of($"{space}={repository}", null), _ => { });

    [Given(@"^Léa, de l'entreprise partenaire Lumen Bank$")]
    public void OfThePartner() => Assert.Equal(Lumen.Id, Lea.PartnerCompany());

    [Given(@"^(\S+), importée sans dépôt rattaché, ouverte à Lumen Bank, avec un guide de migration qui cite (\S+)$")]
    public Task ImportedAlone(string api, string cited) => ImportAsync(api, new ImportingRepositories([], []), cited);

    [Given(@"^(\S+), importée de (\S+), ouverte à Lumen Bank, avec un guide de migration qui cite (\S+)$")]
    public Task Imported(string api, string repository, string cited) => ImportAsync(api, new ImportingRepositories([Named(repository)], []), cited);

    [Given(@"^(\S+), dont l'importeur a perdu (\S+), ouverte à Lumen Bank, avec un guide de migration qui cite (\S+)$")]
    public Task ImporterFailing(string api, string repository, string cited) => ImportAsync(api, new ImportingRepositories([], [Named(repository)]), cited);

    [Given(@"^(\S+) est affectée à (\S+)$")]
    [When(@"^Nadia affecte (\S+) à (\S+)$")]
    public Task Assigns(string api, string space) => DecideAsync((held, trace) =>
        held.Assign(new ApiAssignment(new ApiName(api), new TeamSpaceId(space)), [], PartnersRead.None, trace));

    [Given(@"^Nadia retire l'affectation d'(\S+)$")]
    [When(@"^Nadia retire l'affectation d'(\S+)$")]
    public Task Withdraws(string api) => DecideAsync((held, trace) => held.Withdraw(new ApiName(api), new PartnersOnceWithdrawn([], LoseIt: true), PartnersRead.None, trace));

    [Given(@"^Nadia rattache (\S+) à (\S+)$")]
    [When(@"^Nadia rattache (\S+) à (\S+)$")]
    public Task Attaches(string repository, string space) => repositories.RecordAsync(new RepositoryDecisionId(Guid.NewGuid()),
        held => held.Attach(new SpaceRepository(new TeamSpaceId(space), Named(repository)), ConfirmedSpaces.None, new RepositoryTrace("Nadia", Pass)), Token);

    [When(@"^Nadia détache (\S+) de (\S+)$")]
    public Task Detaches(string repository, string space) => repositories.RecordAsync(new RepositoryDecisionId(Guid.NewGuid()),
        held => held.Detach(new SpaceRepository(new TeamSpaceId(space), Named(repository)), new RepositoryTrace("Nadia", Pass)), Token);

    [Given(@"^(\S+) est publique$")]
    public Task Public(string api) => new FileVisibilityJournal(directory).RecordAsync(new ApiName(api), new VisibilityDecisionId(Guid.NewGuid()), new VisibilityDecision(
        new VisibilityChange(ApiVisibility.Internal, ApiVisibility.Public), new VisibilityTrace(new VisibilityDecider("Claire", new TeamSpaceId("checkout")), Pass)), Token);

    [Given(@"^l'opération facture\.purger d'(\S+) est masquée aux partenaires$")]
    public Task Masked(string api) => Openings().RecordAsync(new PartnerDecisionId(Guid.NewGuid()), new PartnerMaskDecision(
        new PartnerMaskMove(new ApiMask(new ApiName(api), new PartnerMask(new MaskedOperation(new OperationKey("DELETE /facture/purger")), null)), PartnerMaskKind.Masking),
        new PartnerDecisionTrace(new PartnerDecider("Claire"), Pass)), Token);

    [When(@"^une ligne du journal (des affectations|des dépôts) ne se lit plus$")]
    public async Task Damaged(string journal)
    {
        Directory.CreateDirectory(Path.Combine(directory, ".access"));
        await File.AppendAllTextAsync(Path.Combine(directory, ".access", journal == "des dépôts" ? "repositories.jsonl" : "api-assignments.jsonl"), """{"id":"7","step":"claimed"}""" + "\n", Token);
    }

    [When(@"^(\S+) disparaît du catalogue$")]
    public Task Gone(string api)
    {
        imported.RemoveAll(one => one.Entry.Api.Identity.Name.Value == api);
        return KeepAsync();
    }

    [Given(@"^une passe du catalogue$")]
    [When(@"^une passe du catalogue$")]
    public async Task APass()
    {
        await KeepAsync();
        await new ProjectPartnerCataloguesUseCase(Kept(), Sources(), Openings(), new PartnersOf(Lumen), new FilePartnerCatalogueStore(directory))
            .HandleAsync(new ProjectPartnerCataloguesCommand(PassId.New()), Token);
        await new ProjectPublicCatalogueUseCase(Kept(), PublicContentOf.Of(new FileApiOperationsStore(directory)), new FileVisibilityJournal(directory), Openings(), new FilePublicCatalogueStore(directory))
            .HandleAsync(new ProjectPublicCatalogueCommand(PassId.New()), Token);
    }

    [Given(@"^Léa voit (.+)$")]
    [Then(@"^Léa voit (.+)$")]
    public async Task Sees(string apis)
    {
        Assert.Equal(apis.Split(", "), (await PortalAsync()).Apis.Select(api => api.Name));
        foreach (var api in apis.Split(", "))
        {
            Assert.Null(await RefusalOfPageAsync(api));
        }
    }

    [Then(@"^Léa ne voit aucune API$")]
    public async Task SeesNothing()
    {
        var portal = await PortalAsync();
        Assert.Empty(portal.Apis);
        Assert.Empty(portal.Notices);
    }

    [Then(@"^la page, l'opération, les changements et le contrat de client d'(\S+) répondent à Léa comme ceux d'api-inconnue$")]
    public async Task AnswersAsUnknown(string api)
    {
        Assert.Equal((typeof(PartnerPageNotFoundException), PartnerPageNotFoundException.Reason), await RefusalOfPageAsync(api));
        Assert.Equal(await RefusalOfPageAsync(Unknown), await RefusalOfPageAsync(api));
        Assert.Equal(await RefusalOfOperationAsync(Unknown), await RefusalOfOperationAsync(api));
        Assert.Equal(await RefusalOfChangesAsync(Unknown), await RefusalOfChangesAsync(api));
        Assert.Equal((typeof(ApiNotInCatalogueException), ApiNotInCatalogueException.Reason), await RefusalOfClientAsync(api));
        Assert.Equal(await RefusalOfClientAsync(Unknown), await RefusalOfClientAsync(api));
    }

    [Then(@"^Léa ne trouve rien en cherchant « (.+) » ni « (.+) »$")]
    public async Task FindsNothing(string name, string operation)
    {
        Assert.Equal(1, (await SearchAsync("api-devis")).Total);
        Assert.Equal((0, 0), ((await SearchAsync(name)).Total, (await SearchAsync(operation)).Total));
    }

    [Then(@"^aucun avis ni aucune ligne de l'index de Léa ne cite (\S+)$")]
    public async Task NoNotice(string api)
    {
        Assert.Equal(["api-devis"], (await PortalAsync()).Notices.Select(notice => notice.Api));
        var index = await new WritePartnerIndexUseCase(Partners(), new PartnersOf(Lumen), Lea, new MessagesOperationContextWording()).HandleAsync(new WritePartnerIndexQuery(Language.French), Token);
        Assert.Contains("## api-devis", index, StringComparison.Ordinal);
        Assert.DoesNotContain(api, index, StringComparison.Ordinal);
    }

    [Then(@"^l'Administration compte (\d+) API pour Lumen Bank$")]
    public async Task Counted(int count) => Assert.Equal(count, Assert.Single((await new ListPartnerCompaniesUseCase(SignedInUser.Administrator(), new PartnersOf(Lumen), Kept(), Openings())
        .HandleAsync(new ListPartnerCompaniesQuery(), Token)).Companies).OpenApis);

    [Given(@"^/llms\.txt cite (.+) sans connexion$")]
    [Then(@"^/llms\.txt cite (.+) sans connexion$")]
    public async Task PublicIndex(string apis)
    {
        var index = await PublicIndexAsync();
        var cited = apis.Split(", ");
        Assert.All(cited, api => Assert.Contains($"- [{api}](", index, StringComparison.Ordinal));
        Assert.Equal(cited.Length, index.Split("- [").Length - 1);
    }

    [Then(@"^/llms\.txt ne cite aucune API sans connexion$")]
    public async Task EmptyPublicIndex() => Assert.DoesNotContain("- [", await PublicIndexAsync(), StringComparison.Ordinal);

    [Then(@"^le Markdown d'(\S+) répond sans connexion comme celui d'api-inconnue$")]
    public async Task PublicMarkdown(string api)
    {
        Assert.Equal((typeof(ApiNotInCatalogueException), ApiNotInCatalogueException.Reason), await RefusalOfPublicAsync(api));
        Assert.Equal(await RefusalOfPublicAsync(Unknown), await RefusalOfPublicAsync(api));
        Assert.Null(await RefusalOfPublicAsync("api-devis"));
    }

    [Then(@"^Léa lit facture\.lire et jamais facture\.purger, et le guide d'(\S+) en entier$")]
    public async Task ReadsTheOpenPart(string api)
    {
        Assert.Equal(["facture.lire"], (await PageAsync(api)).Operations.Select(operation => operation.Operation));
        await ReadsTheGuide(api);
    }

    [Given(@"^Léa lit le guide d'(\S+) en entier$")]
    [Then(@"^Léa lit le guide d'(\S+) en entier$")]
    public async Task ReadsTheGuide(string api) => Assert.Equal("Voir api-facture.", await ExplanationAsync(api));

    [Then(@"^Léa ne lit plus l'explication du guide d'(\S+)$")]
    public async Task ReadsTheGuideNoMore(string api) => Assert.Null(await ExplanationAsync(api));

    [Then(@"^l'équipe d'(\S+) lit qu'un guide n'est pas montré en entier$")]
    public async Task TheTeamIsTold(string api) => Assert.Equal(1, (await new ReadPartnerOpeningsUseCase(Kept(), Sources(), new PartnersOf(Lumen), Openings(), SignedInUser.ManagerOf("checkout"))
        .HandleAsync(new ReadPartnerOpeningsQuery(new ApiName(api)), Token)).GuidesWithheld);

    [Then(@"^le journal des ouvertures n'a que ses (\d+) premières décisions$")]
    public async Task NoNewOpening(int count) => Assert.Equal(count, (await Openings().ReadAsync(Token)).Count());

    [Then(@"^le catalogue de l'entreprise montre encore (\S+)$")]
    public async Task TheCompanyReads(string api) => Assert.True((await Kept().ReadAsync(Token))!.Entries.Named(new ApiName(api))!.Import.Owner.IsUnknown());

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static RepositoryName Named(string repository) => new(Forge.GitHub, repository);

    private static async Task<(Type, string)?> RefusalAsync(Func<Task> reading) =>
        await Record.ExceptionAsync(reading) is { } refused ? (refused.GetType(), refused.Message) : null;

    private Task<(Type, string)?> RefusalOfPageAsync(string api) => RefusalAsync(() => PageAsync(api));

    private Task<(Type, string)?> RefusalOfOperationAsync(string api) => RefusalAsync(() =>
        new ReadPartnerOperationUseCase(Partners(), Lea).HandleAsync(new ReadPartnerOperationQuery(api, api[4..] + ".lire"), Token));

    private Task<(Type, string)?> RefusalOfChangesAsync(string api) => RefusalAsync(() => ChangesAsync(api));

    private Task<(Type, string)?> RefusalOfClientAsync(string api) => RefusalAsync(() => new ReadPartnerClientContractUseCase(
        new PartnerClientContractSources(Partners(), new FilePartnerMockStore(directory), Openings(), new FileVisibilityJournal(directory), new FileSandboxRepositoryJournal(directory)),
        new YamlMockServedContracts(), new Uri("https://microcks.acme.test"), Lea).HandleAsync(new ReadPartnerClientContractQuery(new ApiName(api)), Token));

    private Task<(Type, string)?> RefusalOfPublicAsync(string api) => RefusalAsync(() => new ReadPublicApiUseCase(Published()).HandleAsync(new ReadPublicApiQuery(new ApiName(api)), Token));

    private Task<PartnerCatalogueViewModel> PortalAsync() => new ReadPartnerCatalogueUseCase(Partners(), new PartnersOf(Lumen), Lea).HandleAsync(new ReadPartnerCatalogueQuery(), Token);

    private Task<PartnerApiPageViewModel> PageAsync(string api) => new ReadPartnerApiUseCase(Partners(), Lea).HandleAsync(new ReadPartnerApiQuery(api), Token);

    private Task<PartnerChangesViewModel> ChangesAsync(string api) => new ReadPartnerChangesUseCase(Partners(), Lea).HandleAsync(new ReadPartnerChangesQuery(api), Token);

    private Task<PartnerSearchViewModel> SearchAsync(string text) => new SearchPartnerCatalogueUseCase(Partners(), Lea).HandleAsync(new SearchPartnerCatalogueQuery(text), Token);

    private async Task<string?> ExplanationAsync(string api) => Assert.Single(Assert.Single((await ChangesAsync(api)).Versions).Changes).Guide.Explanation;

    private async Task<string> PublicIndexAsync() => new WritePublicCatalogueIndexUseCase(new MessagesOperationContextWording()).Handle(
        new WritePublicCatalogueIndexQuery(await new ReadPublicCatalogueUseCase(Published()).HandleAsync(new ReadPublicCatalogueQuery(), Token), Language.French));

    private CatalogueOwnedNow Owned() => new(new FileCatalogueStore(directory), new TeamSpaceRepositoryOwners(repositories));

    private VisibleKeptCatalogue Kept() => new(Owned(), new FileVisibilityJournal(directory));

    private PartnerViewsOfOwnedApis Partners() => new(new FilePartnerCatalogueStore(directory), Owned());

    private PublicViewOfOwnedApis Published() => new(new FilePublicCatalogueStore(directory), Owned());

    private FilePartnerDecisionJournal Openings() => new(directory);

    private IPartnerContentSources Sources() => PartnerContentOf.Of(new FileApiOperationsStore(directory), new FileMigrationGuideJournal(directory));

    private Task<ApiAssignmentDecision?> DecideAsync(Func<Domain.TeamContext.ApiAssignments, ApiAssignmentTrace, ApiAssignmentDecision> decide) => repositories.Assignments.RecordAsync(
        new ApiAssignmentDecisionId(Guid.NewGuid()), (held, _) => Task.FromResult(decide(held, new ApiAssignmentTrace("Nadia", Pass))), Token);

    private Task KeepAsync() => new FileCatalogueStore(directory).WriteAsync(InternalCatalogue.Of(
        CatalogueEntries.Of(imported.Select(one => one.Entry), []), new CataloguePass(Pass, VersionComparisons.Of(imported.Select(one => one.Proposed)))), Token);

    /// <summary>An API with two operations, a version 2.0 that adds a required field to the first, whose published guide cites an API, and its opening to Lumen Bank.</summary>
    private async Task ImportAsync(string api, ImportingRepositories importers, string cited)
    {
        var (name, word) = (new ApiName(api), api[4..]);
        var read = new OperationName(new OperationKey($"GET /{word}/lire"), new OperationId(word + ".lire"));
        var change = PaymentsProposal.Change("request", "body.reason", "required", string.Empty, "added", "breaking");
        var proposed = Proposed(name, new ChangedOperation(read, new OperationChanges([change])));
        imported.Add((new CatalogueEntry(new ServedApi(ApiIdentity.Of(api, "1.0"), ApiProtocol.Rest),
            new ApiImport(ApiOwner.Common(), new ImportOrigin(new ImportDate(Pass), new ImportRepositories(null, importers)))), proposed));
        await new FileApiOperationsStore(directory).WriteAsync(ApiIdentity.Of(api, "1.0"), new CatalogueOperationDescription(
            [new CatalogueOperation(read.Key.Value, word + ".lire", null, []), new CatalogueOperation($"DELETE /{word}/purger", word + ".purger", null, [])]), new OperationsTraffic(Pass, []), [], Token);
        await new FileMigrationGuideJournal(directory).RecordAsync(name, new MigrationGuideReview(MigrationGuideId.Of(proposed, new NamedChange(read, change)),
            new GuideVerdict(new GuideReviewer(new TeamSpaceId("checkout"), Pass), new PublishedGuide(new GuideExplanation($"Voir {cited}."), null))), Token);
        await Openings().RecordAsync(new PartnerDecisionId(Guid.NewGuid()), new PartnerDecision(
            new PartnerMove(new PartnerOpening(name, Lumen.Id), PartnerDecisionKind.Opening), new PartnerDecisionTrace(new PartnerDecider("Claire"), Pass)), Token);
    }

    private static VersionComparison Proposed(ApiName api, ChangedOperation changed) => new(
        new ComparisonSubject(api, new ProposingPullRequest(new PullRequestKey(Named("acme/checkout-api"), new PullRequestNumber(42)),
            new PullRequestHead(new Uri("https://github.com/acme/checkout-api/pull/42"), new CommitId("a1b2c3d")))),
        new ComparisonOutcome(
            new ComparisonBasis(new ComparedVersions(new ApiVersion("1.0"), new ApiVersion("2.0")), new ComparisonPrint(new OperationsPrint("sha256:1.0"), new OperationsPrint("sha256:2.0"))),
            new ComparisonFindings(ComparisonState.ProposedAt(Pass), ChangedOperations.Of([changed]))));
}
