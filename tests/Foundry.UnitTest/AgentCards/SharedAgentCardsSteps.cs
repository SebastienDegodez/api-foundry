// Bindings of shared-agent-cards.feature: a pass keeps the cards (KeepAgentCardsUseCase) from the places the real adapter finds in what
// Microcks imports (ForgeAgentCardFiles), in the real store of files; the repository is in memory.
using Foundry.Application.Catalogue;
using Foundry.Application.Design.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Reqnroll;

namespace Foundry.UnitTest.AgentCards;

[Binding]
[Scope(Tag = "shared-agent-cards")]
public sealed class SharedAgentCardsSteps : IDisposable
{
    private static readonly DateTimeOffset Pass = new(2026, 12, 29, 9, 0, 0, TimeSpan.Zero);

    private readonly DirectoryInfo shared = Directory.CreateTempSubdirectory("foundry-shared-agent-cards-");
    private readonly KeptCatalogue catalogue = new();
    private readonly Imports imports = new();
    private readonly Folders folders = new();
    private readonly AgentCardReader reader = new();
    private readonly CountedDocuments documents;
    private readonly AgentCardsStore store;

    public SharedAgentCardsSteps()
    {
        documents = new CountedDocuments(new ApiDocumentFiles(shared.FullName, AgentCardsStore.Folder));
        store = new AgentCardsStore(documents);
    }

    public void Dispose() => shared.Delete(recursive: true);

    [Given(@"^(acme-\S+), (?:de|privée à) (\S+), dont le contrat est « (\S+) »$")]
    public void AnApi(string api, string team, string contract) => imports.Served.Add(new ImportedApi(api, team, [contract]));

    [Given(@"^la carte « (\S+) » dans « (\S+) », qui parle d'(\S+)$")]
    public void ACard(string file, string folder, string api) => folders.Files[folder + "/" + file] = WrittenCard.With("name", $"\"Agent d'{api}\"");

    [Given(@"^une carte « (\S+) » invalide dans « (\S+) »$")]
    public void AnInvalidCard(string file, string folder) => folders.Files[folder + "/" + file] = "{}";

    [Given(@"^(acme-\S+) est importée d'« (\S+) »$")]
    public void ImportedFrom(string api, string contract) => Change(api, one => one with { Contracts = [contract] });

    [Given(@"^(acme-\S+) est aussi importée d'« (\S+) »$")]
    public void AlsoImportedFrom(string api, string contract) => Change(api, one => one with { Contracts = [.. one.Contracts, contract] });

    [Given(@"^l'import d'(acme-\S+) échoue$")]
    public void ImportFails(string api) => Change(api, one => one with { Failed = true });

    [Given(@"^l'import d'(acme-\S+) réussit de nouveau$")]
    public void ImportSucceeds(string api) => Change(api, one => one with { Failed = false });

    [Given(@"^(acme-\S+) quitte Microcks$")]
    public void Leaves(string api) => imports.Served.RemoveAll(one => one.Name == api);

    [Given(@"^(acme-\S+) n'est plus que proposée d'après son trafic$")]
    public void OnlyProposed(string api) => Change(api, one => one with { Proposed = true, Failed = true });

    [Given(@"^la version (\S+) d'(acme-\S+) est aussi importée d'« (\S+) »$")]
    public void AnotherVersion(string version, string api, string contract) =>
        imports.Served.Add(imports.Served.Single(one => one.Name == api) with { Version = version, Contracts = [contract] });

    [When("^les imports arrivent dans l'ordre inverse$")]
    public void Reversed() => imports.Served.Reverse();

    [Given("^une passe du catalogue$")]
    public async Task APass()
    {
        await catalogue.WriteAsync(InternalCatalogue.Of([.. imports.Served.Select(api => api.Entry())], Pass), Stop);
        var files = new ForgeAgentCardFiles(imports, new Dictionary<Forge, IRepositoryFilesForge> { [Forge.GitHub] = folders });
        await new KeepAgentCardsUseCase(catalogue, files, reader, store).HandleAsync(new KeepAgentCardsCommand(PassId.New()), Stop);
    }

    [Given("^le dépôt ne répond pas pendant une passe du catalogue$")]
    public async Task APassWithoutAnswer()
    {
        folders.Stopped = true;
        await Assert.ThrowsAsync<AggregateException>(APass);
        folders.Stopped = false;
    }

    [Then("^une passe du catalogue n'écrit rien$")]
    public async Task WritesNothing()
    {
        var before = documents.Written;
        await APass();
        Assert.Equal(before, documents.Written);
    }

    [Then(@"^Karim, de (\S+), ne lit aucun agent pour (\S+)$")]
    public async Task NoAgent(string team, string api) => Assert.Null((await AgentAsync(api, team)).Card);

    [Then(@"^Karim, de (\S+), lit pour (\S+) l'agent qui parle d'(\S+)$")]
    public async Task TheAgent(string team, string api, string subject) => Assert.Equal("Agent d'" + subject, (await AgentAsync(api, team)).Card?.Name);

    [Then(@"^Inès, de (\S+), a un fichier à corriger pour (\S+)$")]
    public async Task ToCorrect(string team, string api) => Assert.NotNull((await AgentAsync(api, team)).Refused);

    [Then(@"^Inès, de (\S+), n'a plus de fichier à corriger pour (\S+)$")]
    public async Task NothingToCorrect(string team, string api) => Assert.Null((await AgentAsync(api, team)).Refused);

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private Task<ApiAgentCardViewModel> AgentAsync(string api, string team) =>
        new ReadAgentCardUseCase(catalogue, store, reader, SignedInUser.MemberOf(team)).HandleAsync(new ReadAgentCardQuery(new ApiName(api)), Stop);

    private void Change(string api, Func<ImportedApi, ImportedApi> change)
    {
        var at = imports.Served.FindIndex(one => one.Name == api);
        imports.Served[at] = change(imports.Served[at]);
    }

    /// <summary>An API Microcks serves, and the files its importers read; while its import fails, Microcks still serves it and names none.</summary>
    private sealed record ImportedApi(string Name, string Team, IReadOnlyList<string> Contracts, bool Failed = false)
    {
        internal string Version { get; init; } = "2.0.0";

        internal bool Proposed { get; init; }

        private static readonly RepositoryName Repository = new(Forge.GitHub, "acme/apis");

        private ApiIdentity Identity => ApiIdentity.Of(Name, Version);

        private ApiOwner Owner => ApiOwner.Of([new TeamSpaceId(Team)]);

        private ServedApi Api => new(Identity, ApiProtocol.Rest);

        internal CatalogueEntry Entry() => Proposed
            ? CatalogueEntry.WithoutContract(Api, Owner, new ContractProposal(new Foundry.Domain.Catalogue.ProposalReview(ProposalReviewState.InReview, new ReviewDates(Pass, null)), new ProposedShape([])))
            : new CatalogueEntry(Api, new ApiImport(Owner, new ImportDate(null)));

        internal PublishedOwnedApi Published() => new(Identity, Owner, [], PublishedApiProtocol.Rest, null, [])
        {
            ContractFiles = Failed ? [] : [.. Contracts.Select(contract => new PublishedContractFile(Repository, contract, "main"))],
        };
    }

    /// <summary>What Microcks serves.</summary>
    private sealed class Imports : IDesignOwnedApis
    {
        internal List<ImportedApi> Served { get; } = [];

        public ValueTask<IReadOnlyList<PublishedOwnedApi>> ImportedAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<IReadOnlyList<PublishedOwnedApi>> ServedAsync(CancellationToken cancellationToken) => ValueTask.FromResult<IReadOnlyList<PublishedOwnedApi>>([.. Served.Select(api => api.Published())]);

        public ValueTask<ApiOwner> OfRepositoryAsync(RepositoryName repository, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    /// <summary>The files of the repository, by their path.</summary>
    private sealed class Folders : IRepositoryFilesForge
    {
        internal Dictionary<string, string> Files { get; } = [];

        internal bool Stopped { get; set; }

        public Task<IReadOnlyList<RepositoryFile>> FilesInAsync(RepositoryFolder folder, CancellationToken cancellationToken) => Stopped
            ? throw new CatalogueRepositoryUnavailableException(new InvalidOperationException("down"))
            : Task.FromResult<IReadOnlyList<RepositoryFile>>([.. Files.Where(file => file.Key.StartsWith(folder.Path + "/", StringComparison.Ordinal))
                .Select(file => new RepositoryFile(file.Key[(folder.Path.Length + 1)..], new RepositoryContent(new BlobId(file.Key), null)))]);

        public Task<RepositoryText?> TextOfAsync(RepositoryFolder folder, RepositoryFile file, CancellationToken cancellationToken) =>
            Task.FromResult<RepositoryText?>(new RepositoryText(Files[folder.PathOf(file)], Pass));
    }

    /// <summary>The documents of the store, counting what is written.</summary>
    private sealed class CountedDocuments(IApiDocuments documents) : IApiDocuments
    {
        internal int Written { get; private set; }

        public Task WriteAsync(ApiName api, string document, CancellationToken cancellationToken)
        {
            Written++;
            return documents.WriteAsync(api, document, cancellationToken);
        }

        public Task<string?> OfAsync(ApiName api, CancellationToken cancellationToken) => documents.OfAsync(api, cancellationToken);

        public Task<IReadOnlyDictionary<ApiName, string>> AmongAsync(IReadOnlyCollection<ApiName> apis, Action<string> unopened, CancellationToken cancellationToken) =>
            documents.AmongAsync(apis, unopened, cancellationToken);
    }
}
