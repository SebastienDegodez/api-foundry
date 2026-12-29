// Bindings of shared-guides.feature, at the use-case level: a pass keeps the guides of each API with the APIs of the same folder
// (KeepApiGuidesUseCase), in the real store of files; a person reads them through what the catalogue lets them see.
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Reqnroll;

namespace Foundry.UnitTest.Guides;

[Binding]
[Scope(Tag = "shared-guides")]
public sealed class SharedGuidesSteps : IDisposable
{
    private static readonly DateTimeOffset Pass = new(2026, 12, 28, 9, 0, 0, TimeSpan.Zero);

    private const string Repository = "acme/shop/apis";

    private static readonly ApiIdentity Ledger = ApiIdentity.Of("acme-ledger", "2.0.0");

    private readonly DirectoryInfo shared = Directory.CreateTempSubdirectory("foundry-shared-guides-");
    private readonly KeptCatalogue catalogue = new();
    private readonly SharedFolders folders = new();
    private readonly ApiGuidesStore store;
    private readonly List<CatalogueEntry> served = [];
    private IKeptCatalogueGateway seen;

    public SharedGuidesSteps()
    {
        store = new ApiGuidesStore(new ApiDocumentFiles(shared.FullName, ApiGuidesStore.Folder));
        seen = catalogue;
    }

    public void Dispose() => shared.Delete(recursive: true);

    [Given(@"^(acme-\S+), de (\S+), dont le contrat est dans « (\S+) » du dépôt (\S+)$")]
    public void AnApi(string api, string team, string folder, string repository) => Serve(ApiIdentity.Of(api, "2.0.0"), team, folder, repository, "main");

    [Given(@"^le guide « (\S+) » intitulé « (.+) » dans « \S+ »$")]
    public void AGuide(string file, string title) => folders.Guides[file] = "# " + title;

    [Given(@"^acme-ledger déplace son contrat dans « (\S+) » du dépôt (\S+), sur (\S+)$")]
    public void Moves(string folder, string repository, string branch) => folders.Put(Ledger, folder, repository, branch);

    [Given(@"^la version (\S+) d'(\S+) est aussi importée d'« (\S+) »$")]
    public void AnotherVersion(string version, string api, string folder) => Serve(ApiIdentity.Of(api, version), "payments-team", folder, Repository, "main");

    [Given(@"^acme-ledger est aussi importée d'« (\S+) »$")]
    public void AnotherFolder(string folder) => folders.Add(Ledger, folder, Repository, "main");

    [Given(@"^plus aucun import ne nomme le contrat d'(\S+)$")]
    public void NoImport(string api) => folders.Forget(ApiIdentity.Of(api, "2.0.0"));

    [Given(@"^(acme-\S+) est de nouveau importée d'« (\S+) »$")]
    public void ImportedAgain(string api, string folder) => folders.Add(ApiIdentity.Of(api, "2.0.0"), folder, Repository, "main");

    [Given("^les guides ont été gardés avant que Foundry retienne les dossiers$")]
    public async Task KeptByThePreviousVersion()
    {
        foreach (var api in served.Select(entry => entry.Api.Identity.Name))
        {
            var kept = await store.OfAsync(api, Stop);
            await store.WriteAsync(api, kept with { Folder = kept.Folder with { Known = [] } }, Stop);
        }
    }

    [Given("^acme-ledger quitte Microcks$")]
    public void Leaves()
    {
        served.RemoveAll(entry => entry.Api.Identity == Ledger);
        folders.Forget(Ledger);
    }

    [When("^les imports arrivent dans l'ordre inverse$")]
    public void Reversed() => folders.Reverse();

    [When("^un administrateur supprime acme-ledger dans Foundry$")]
    public void Deleted() => seen = new WithoutLedger(seen);

    [Then("^une passe du catalogue n'écrit rien$")]
    public async Task WritesNothing()
    {
        var before = Documents();
        foreach (var file in before.Keys)
        {
            File.SetLastWriteTimeUtc(file, Pass.UtcDateTime);
        }

        await APass();
        Assert.All(Documents(), file => Assert.Equal(Pass.UtcDateTime, file.Value));
        Assert.Equal(before.Keys, Documents().Keys);
    }

    [Given("^le dépôt ne répond plus$")]
    public void NoAnswer() => folders.Stopped = true;

    [Given("^une passe du catalogue$")]
    public async Task APass()
    {
        await catalogue.WriteAsync(InternalCatalogue.Of(served, Pass), Stop);
        await new KeepApiGuidesUseCase(catalogue, folders, store).HandleAsync(new KeepApiGuidesCommand(PassId.New()), Stop);
    }

    [Given("^une passe du catalogue le dit$")]
    public Task APassThatTells() => Assert.ThrowsAsync<AggregateException>(APass);

    [StepDefinition(@"^payments-team rend (\S+) (privée|interne)$")]
    public void Decides(string api, string visibility)
    {
        var decided = visibility == "privée" ? ApiVisibility.Private : ApiVisibility.Internal;
        seen = new HidingCatalogue(catalogue, PrivateApis.Of([KeyValuePair.Create(new ApiName(api), VisibilityDecisions.Of([new VisibilityDecision(
            new VisibilityChange(ApiVisibility.Internal, decided), new VisibilityTrace(new VisibilityDecider("Inès", new TeamSpaceId("payments-team")), Pass))]))]));
    }

    [Then(@"^\S+, de (\S+), lit pour (\S+) « (.*) »$")]
    public async Task Reads(string team, string api, string titles) =>
        Assert.Equal(titles, string.Join(", ", (await GuidesAsync(api, team)).Guides.Select(guide => guide.Title)));

    [Then(@"^\S+, de (\S+), ne lit aucun guide d'(\S+)$")]
    public Task ReadsNone(string team, string api) => Reads(team, api, string.Empty);

    [Then(@"^\S+, de (\S+), reçoit pour « (\S+) » la réponse d'un guide inconnu$")]
    public Task UnknownGuide(string team, string file) => Assert.ThrowsAsync<ApiGuideNotFoundException>(() =>
        new ReadApiGuideUseCase(seen, store, SignedInUser.MemberOf(team)).HandleAsync(new ReadApiGuideQuery(new ApiName("acme-payments"), file), Stop));

    [Then(@"^\S+, de (\S+), n'est prévenue? de rien$")]
    public Task ToldNothing(string team) => ToldNothingOf(team, "acme-payments");

    [Then(@"^\S+, de (\S+), n'est prévenu de rien pour (\S+)$")]
    public async Task ToldNothingOf(string team, string api)
    {
        var read = await GuidesAsync(api, team);
        Assert.Equal((false, null), (read.SharedWithPrivate, read.LeftOut));
    }

    [Then(@"^\S+, de (\S+), est prévenue que les autres équipes ne les lisent pas$")]
    public async Task Told(string team) => Assert.True((await GuidesAsync("acme-payments", team)).SharedWithPrivate);

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private Task<ApiGuidesViewModel> GuidesAsync(string api, string team) =>
        new ReadApiGuidesUseCase(seen, store, SignedInUser.MemberOf(team)).HandleAsync(new ReadApiGuidesQuery(new ApiName(api)), Stop);

    private Dictionary<string, DateTime> Documents() =>
        shared.GetFiles("*", SearchOption.AllDirectories).OrderBy(file => file.FullName, StringComparer.Ordinal).ToDictionary(file => file.FullName, file => file.LastWriteTimeUtc);

    private void Serve(ApiIdentity api, string team, string folder, string repository, string branch)
    {
        served.Add(new CatalogueEntry(new ServedApi(api, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId(team)]), new ImportDate(null))));
        folders.Put(api, folder, repository, branch);
    }

    /// <summary>The catalogue everything is read from once acme-ledger is deleted in Foundry: Microcks, and the decisions of visibility, still hold it.</summary>
    private sealed class WithoutLedger(IKeptCatalogueGateway whole) : IKeptCatalogueGateway
    {
        public async Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) =>
            (await whole.ReadAsync(cancellationToken))?.Without(new HashSet<ApiName> { Ledger.Name });

        public Task<PrivateApis> PrivateApisAsync(CancellationToken cancellationToken) => whole.PrivateApisAsync(cancellationToken);
    }

    /// <summary>The folder of the guides of each API, where APIs may share one; every folder holds the same guides.</summary>
    private sealed class SharedFolders : IGuideFoldersGateway
    {
        private readonly List<(ApiIdentity Api, RepositoryFolder Folder)> known = [];

        public Dictionary<string, string> Guides { get; } = [];

        public bool Stopped { get; set; }

        public void Put(ApiIdentity api, string folder, string repository, string branch)
        {
            Forget(api);
            Add(api, folder, repository, branch);
        }

        public void Add(ApiIdentity api, string folder, string repository, string branch) =>
            known.Add((api, new RepositoryFolder(new RepositoryName(Forge.AzureDevOps, repository), folder + "/guides", branch)));

        public void Forget(ApiIdentity api) => known.RemoveAll(one => one.Api == api);

        public void Reverse() => known.Reverse();

        public Task<ILookup<ApiIdentity, RepositoryFolder>> FoldersAsync(CancellationToken cancellationToken) =>
            Task.FromResult(known.ToLookup(one => one.Api, one => one.Folder));

        public Task<IReadOnlyList<RepositoryFile>> FilesInAsync(RepositoryFolder folder, CancellationToken cancellationToken) => Stopped
            ? throw new CatalogueRepositoryUnavailableException(new InvalidOperationException("the repository does not answer"))
            : Task.FromResult<IReadOnlyList<RepositoryFile>>([.. Guides.Keys.Select(file => new RepositoryFile(file, new RepositoryContent(new BlobId("aa11"), 10)))]);

        public Task<RepositoryText?> TextOfAsync(RepositoryFolder folder, RepositoryFile file, CancellationToken cancellationToken) =>
            Task.FromResult<RepositoryText?>(new RepositoryText(Guides[file.Name], Pass));
    }
}
