using Foundry.UnitTest.AgentCards;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Foundry.Application.Catalogue;
using Foundry.Application.ClientGeneration;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.Messages;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.ClientGeneration;
using Reqnroll;

// Bindings of private-api.feature: a private API hidden from the other teams at the use-case level (A5.2, NFR-A02, AC-03).
// The internal view and the operations are the documents the last pass kept (KeptCatalogue, KeptOperations); the decisions
// are kept in the real file journal, in a temporary directory, and the use cases read the catalogue through the adapter the
// host wires (VisibleKeptCatalogue): each one hides the private APIs by the rule of the domain. Karim and Inès read the
// catalogue (ReadCatalogueUseCase), the page of an API (ReadApiOperationUseCase), the search (SearchCatalogueUseCase), the
// index /llms.txt signed in (ReadCatalogueUseCase, then WriteCatalogueIndexUseCase), the visibility (ReadApiVisibilityUseCase)
// and the SDK repositories of an API (ReadApiSdkRepositoriesUseCase, kept in the real FileSdkRepositories of the same directory).
namespace Foundry.UnitTest.Visibility;

[Binding]
[Scope(Tag = "private-api")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class PrivateApiSteps : IDisposable
{
    private static readonly CatalogueFieldRules NoRule = new([], null, null, null, null, null, null, null);

    private readonly List<CatalogueEntry> entries = [];
    private readonly KeptOperations operations = new();
    private readonly InstanceClock clock = new();
    private readonly string directory = Path.Combine(Path.GetTempPath(), "foundry-private-" + Guid.NewGuid().ToString("N"));
    private KeptCatalogue catalogue = new();
    private CatalogueViewModel? listed;
    private CatalogueSearchViewModel? found;
    private IReadOnlyList<SdkRepositoryViewModel>? sdkRepositories;
    private string? index;
    private readonly List<string> refusals = [];
    private Exception? refusal;

    public void Dispose()
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Given(@"^(\S+) v(\S+) de (\S+), avec l'opération (\S+), au catalogue$")]
    public void AnApiOfTheCatalogue(string name, string version, string team, string operation)
    {
        var api = ApiIdentity.Of(name, version);
        entries.Add(new CatalogueEntry(new ServedApi(api, ApiProtocol.Rest),
            new ApiImport(ApiOwner.Of([new TeamSpaceId(team)]), new ImportDate(new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero)))));
        operations.Describe(api, new CatalogueOperationDescription(
            [new CatalogueOperation("GET /" + operation.Replace('.', '/'), operation, null, [new("id", "path", new("string", null, null, null), true, NoRule)])]));
    }

    [Given(@"^une passe du catalogue faite le (\d{4}-\d{2}-\d{2}) à (\d{2}:\d{2})$")]
    public void APassOfTheCatalogue(string day, string time)
    {
        clock.Now = At(day, time);
        catalogue = new KeptCatalogue(InternalCatalogue.Of(CatalogueEntries.Of(entries, []), new CataloguePass(clock.Now, VersionComparisons.None)));
    }

    [Given(@"^Inès, Administratrice d'espace de (\S+), rend (\S+) (privée|interne) le (\d{4}-\d{2}-\d{2})$")]
    public async Task InesChooses(string team, string name, string visibility, string day)
    {
        clock.Now = At(day, "09:00");
        await new ChooseApiVisibilityUseCase(Visible(), Journal(), clock, SignedInUser.ManagerOf(team)).HandleAsync(
            new ChooseApiVisibilityCommand(new VisibilityDecisionId(Guid.NewGuid()), new ApiName(name),
                visibility == "privée" ? ApiVisibility.Private : ApiVisibility.Internal, "Inès"),
            TestContext.Current.CancellationToken);
    }

    [When(@"^(?:Karim|Inès), de (\S+), ouvre le catalogue$")]
    public async Task SomeoneOpensTheCatalogue(string team) => listed = await CatalogueOf(team);

    [When(@"^Karim, de (\S+), ouvre la page d'(\S+), puis celle d'(\S+)$")]
    public async Task KarimOpensTwoPages(string team, string first, string second)
    {
        refusals.Add(await RefusalOf(() => PageOf(first, team)));
        refusals.Add(await RefusalOf(() => PageOf(second, team)));
    }

    [When(@"^Karim, de (\S+), ouvre la visibilité d'(\S+), puis celle d'(\S+)$")]
    public async Task KarimOpensTwoVisibilities(string team, string first, string second)
    {
        refusals.Add(await RefusalOf(() => VisibilityOf(first, team)));
        refusals.Add(await RefusalOf(() => VisibilityOf(second, team)));
    }

    [When(@"^Karim, de (\S+), cherche « (.+) »$")]
    public async Task KarimSearches(string team, string text) =>
        found = await new SearchCatalogueUseCase(Visible(), SearchedIn.Of(operations), NoAgentCards.Instance, new AgentCardReader(), SignedInUser.MemberOf(team))
            .HandleAsync(new SearchCatalogueQuery(text), TestContext.Current.CancellationToken);

    [When(@"^Karim, de (\S+), lit /llms\.txt connecté$")]
    public async Task KarimReadsTheIndex(string team) =>
        index = new WriteCatalogueIndexUseCase(new MessagesOperationContextWording())
            .Handle(new WriteCatalogueIndexQuery(await CatalogueOf(team), Language.French));

    [Given(@"^un catalogue qu'aucune passe n'a encore écrit$")]
    public void NoPassYet() => catalogue = new KeptCatalogue();

    [When(@"^Karim, de (\S+), demande quelque chose sur (\S+), puis sur (\S+)$")]
    public async Task KarimAsksAboutTwo(string team, string first, string second)
    {
        refusals.Add(await RefusalOf(() => AskAsync(first, SignedInUser.MemberOf(team))));
        refusals.Add(await RefusalOf(() => AskAsync(second, SignedInUser.MemberOf(team))));
    }

    [When(@"^(?:Karim|Inès), de (\S+), demande quelque chose sur (\S+)$")]
    public async Task SomeoneAsksAbout(string team, string name) => refusal = await Record.ExceptionAsync(() => AskAsync(name, SignedInUser.MemberOf(team)));

    [When(@"^Paul, d'une entreprise partenaire, demande quelque chose sur (\S+)$")]
    public async Task APartnerAsksAbout(string name) => refusal = await Record.ExceptionAsync(() => AskAsync(name, PartnerUser.Of("lumen-bank")));

    [Then(@"^l'appel continue$")]
    public void TheCallGoesOn() => Assert.Null(refusal);

    [Then(@"^l'appel est refusé : aucune API de ce nom dans le catalogue$")]
    public void RefusedAsUnknown() => Assert.IsType<ApiNotInCatalogueException>(refusal);

    [Then(@"^l'appel est refusé : réservé aux personnes de l'entreprise$")]
    public void RefusedAsAPartner() => Assert.IsType<NotAnInternalUserException>(refusal);

    [Given(@"^(\S+), dépôt SDK \.NET d'(\S+) donné par l'administrateur$")]
    public Task AnSdkRepositoryIsGiven(string repository, string name) =>
        SdkRepositoryStore().RecordAsync(new SdkRepositoryId(Guid.NewGuid()),
            new SdkRepository(new SdkTarget(new ApiName(name), ClientLanguage.CSharp), new RepositoryName(Forge.GitHub, repository)),
            TestContext.Current.CancellationToken);

    [When(@"^Karim, de (\S+), ouvre l'onglet « SDK » d'(\S+)$")]
    public async Task KarimOpensTheSdkTab(string team, string name) => sdkRepositories = await SdkRepositoriesOf(name, team);

    [Then(@"^l'onglet ne montre aucun dépôt SDK, comme pour une API inexistante$")]
    public async Task TheSdkTabShowsNone()
    {
        Assert.Empty(sdkRepositories ?? throw new InvalidOperationException("no SDK tab was opened"));
        Assert.Empty(await SdkRepositoriesOf("acme-inexistante", "checkout-team"));
    }

    [Then(@"^(?:Karim|Inès), de (\S+), lit (\S+) dans l'onglet « SDK » d'(\S+)$")]
    public async Task SomeoneReadsTheSdkRepository(string team, string repository, string name) =>
        Assert.Equal(repository, Assert.Single(await SdkRepositoriesOf(name, team)).Repository);

    [Then(@"^le catalogue liste (\S+)$")]
    public void TheCatalogueLists(string name) => Assert.Contains(Listed(), api => api.Api.Name.Value == name);

    [Then(@"^le catalogue ne liste pas (\S+)$")]
    public void TheCatalogueDoesNotList(string name) => Assert.DoesNotContain(Listed(), api => api.Api.Name.Value == name);

    [Then(@"^les deux pages sont refusées avec la même réponse, au nom demandé près$")]
    public void BothPagesAreRefusedAlike()
    {
        Assert.Equal(2, refusals.Count);
        Assert.Single(refusals.Distinct());
    }

    [Then(@"^la recherche ne trouve rien$")]
    public void TheSearchFindsNothing()
    {
        Assert.Empty(Found().Results);
        Assert.Equal(0, Found().Total);
    }

    [Then(@"^la recherche trouve (\S+) seule$")]
    public void TheSearchFindsOnly(string name)
    {
        Assert.Equal(1, Found().Total);
        Assert.Equal(name, Assert.Single(Found().Results).Api.Name.Value);
    }

    [Then(@"^l'index cite (\S+)$")]
    public void TheIndexCites(string name) => Assert.Contains($"[{name}]", Index(), StringComparison.Ordinal);

    [Then(@"^l'index ne cite pas (\S+)$")]
    public void TheIndexDoesNotCite(string name) => Assert.DoesNotContain(name, Index(), StringComparison.Ordinal);

    [Then(@"^Inès, de (\S+), ouvre la page d'(\S+) avec l'opération (\S+)$")]
    public async Task InesOpensThePage(string team, string name, string operation) =>
        Assert.Equal(operation, Assert.Single((await PageOf(name, team)).Operations).Operation);

    [Then(@"^Inès, de (\S+), lit la visibilité « Privée » d'(\S+)$")]
    public async Task InesReadsPrivate(string team, string name) => Assert.Equal(ApiVisibility.Private, (await VisibilityOf(name, team)).Visibility);

    private async Task<object?> AskAsync(string name, IUserAuthorization person)
    {
        await new CheckApiSeenUseCase(Visible(), person).HandleAsync(new CheckApiSeenQuery(new ApiName(name)), TestContext.Current.CancellationToken);
        return null;
    }

    private Task<CatalogueViewModel> CatalogueOf(string team) =>
        new ReadCatalogueUseCase(Visible(), operations, new StalenessThreshold(TimeSpan.FromDays(7)), clock, SignedInUser.MemberOf(team))
            .HandleAsync(new ReadCatalogueQuery(CatalogueScopeChoice.All, null), TestContext.Current.CancellationToken);

    private Task<ApiOperationViewModel> PageOf(string name, string team) =>
        new ReadApiOperationUseCase(Visible(), operations, new CatalogueFreshness(new StalenessThreshold(TimeSpan.FromDays(7)), clock), null, SignedInUser.MemberOf(team))
            .HandleAsync(new ReadApiOperationQuery(new ApiName(name), null), TestContext.Current.CancellationToken);

    private Task<ApiVisibilityViewModel> VisibilityOf(string name, string team) =>
        new ReadApiVisibilityUseCase(Visible(), Journal(), SignedInUser.MemberOf(team))
            .HandleAsync(new ReadApiVisibilityQuery(new ApiName(name)), TestContext.Current.CancellationToken);

    private Task<IReadOnlyList<SdkRepositoryViewModel>> SdkRepositoriesOf(string name, string team) =>
        new ReadApiSdkRepositoriesUseCase(SdkRepositoryStore(), new CatalogueSdkApiSightings(new SeenApis(Visible()), new ContractsInForce(Visible(), null!, null)), SignedInUser.MemberOf(team), NeverInitialised.Repositories, NeverInitialised.Repositories)
            .HandleAsync(new ReadApiSdkRepositoriesQuery(new ApiName(name)), TestContext.Current.CancellationToken);

    private FileSdkRepositories SdkRepositoryStore() => new(directory);

    /// <summary>The refusal, with the name asked replaced: the answer must not tell an API hidden from one that does not exist.</summary>
    private static async Task<string> RefusalOf<T>(Func<Task<T>> read)
    {
        var refused = await Assert.ThrowsAsync<ApiNotInCatalogueException>(read);
        return refused.Message.Replace(refused.Api.Value, "{api}", StringComparison.Ordinal);
    }

    private VisibleKeptCatalogue Visible() => new(catalogue, Journal());

    private FileVisibilityJournal Journal() => new(directory);

    private IReadOnlyList<CatalogueApiViewModel> Listed() => (listed ?? throw new InvalidOperationException("no catalogue was opened")).Apis;

    private CatalogueSearchViewModel Found() => found ?? throw new InvalidOperationException("no search was made");

    private string Index() => index ?? throw new InvalidOperationException("no index was read");

    private static DateTimeOffset At(string day, string time) =>
        DateTimeOffset.ParseExact(day + " " + time, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    private sealed class KeptOperations : IKeptApiOperationsGateway
    {
        private readonly Dictionary<ApiIdentity, CatalogueOperationDescription> kept = [];

        public void Describe(ApiIdentity api, CatalogueOperationDescription described) => kept[api] = described;

        public Task<CatalogueOperationDescription?> ReadAsync(ApiIdentity api, CancellationToken cancellationToken) => Task.FromResult(kept.GetValueOrDefault(api));

        public Task<OperationsTraffic?> TrafficOfAsync(ApiIdentity api, CancellationToken cancellationToken) => Task.FromResult<OperationsTraffic?>(null);

        public Task<IReadOnlyList<ImportedExampleRequest>> ExampleRequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ImportedExampleRequest>>([]);

        public Task<IReadOnlyList<CatalogueAnswer>> AnswersOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CatalogueAnswer>>([]);
    }
}
