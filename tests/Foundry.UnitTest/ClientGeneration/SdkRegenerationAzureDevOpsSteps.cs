using System.Diagnostics.CodeAnalysis;
using System.Text;
using Foundry.Application.Access;
using Foundry.Application.Catalogue;
using Foundry.Application.ClientGeneration;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design.Published;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.AzureDevOps;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.DomainEvents;
using Foundry.Infrastructure.Forges;
using Foundry.SharedKernel.Events;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.MigrationGuides;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Reqnroll;

// Bindings of sdk-regeneration-azure-devops.feature (EP-007), at the use-case level, as SdkRegenerationSteps on GitHub: the same use cases,
// the same journals in a folder of their own, on repositories of Azure DevOps held in memory. A pipeline is the issuer its token names, which
// IdentifyPipelineIssuerUseCase is asked first at every call, then its run. The token itself, the REST API of Azure DevOps, the routes and
// the pipeline of the template are Foundry.IntegrationTest.

namespace Foundry.UnitTest.ClientGeneration;

[Binding]
[Scope(Tag = "sdk-regeneration-azure-devops")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class SdkRegenerationAzureDevOpsSteps : IDisposable
{
    private const string ContractPath = "openapi/acme-payments.yaml";
    private const string Platform = "https://vstoken.dev.azure.com/";
    private const string Contoso = "7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913";
    private const string Fabrikam = "1d0c9b8a-7f6e-4d5c-8b3a-291807f6e5d4";
    private const string OrderWeb = "5e2b7c10-93ad-4f68-b0c4-6d1e8a9f3b27";
    private const string CreatedAgain = "c0ffee00-93ad-4f68-b0c4-6d1e8a9f3b27";

    private static readonly DateTimeOffset PassedAt = new(2027, 1, 14, 9, 0, 0, TimeSpan.Zero);
    private static readonly Uri Mocks = new("http://microcks.acme.internal:8080");
    private static readonly RepositoryName Sdk = new(Forge.AzureDevOps, "contoso/payments/acme-payments-sdk-dotnet");
    private static readonly RepositoryName Contract = new(Forge.AzureDevOps, "contoso/payments/acme-payments-contract");
    private static readonly SdkTarget Target = new(new ApiName("acme-payments"), ClientLanguage.CSharp);
    private static readonly PipelineAccess SdkAccess = new(Target.Api, Sdk);
    private static readonly PipelineRun Pipeline = new(InContoso(AzureRepos.SdkId), PipelineTrigger.OfPipeline("refs/heads/main", AzureRepos.Pipeline));

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-sdk-regeneration-azure-").FullName;
    private readonly Kept catalogue = new();
    private readonly AzureRepos forge = new();
    private readonly ImportedApis apis = new();
    private readonly AzureDevOpsIssuers issuers = new(Platform.TrimEnd('/'), new ConsoleForgeLog());
    private readonly SdkContractSearches searches = new(TimeProvider.System, _ => { });
    private readonly ServiceProvider services;
    private string asked = string.Empty;
    private PipelineRun? asking;
    private byte[]? received;
    private Exception? refusal;

    public SdkRegenerationAzureDevOpsSteps() => services = new ServiceCollection()
        .AddSingleton(typeof(ILogger<>), typeof(NullLogger<>))
        .AddDomainEventsModule()
        .AddScoped<IDomainEventHandler<SdkContractImported>>(_ => new RequestSdkRegenerationHandler(Repositories, new OnTheFirstContract(), new ForgeSdkRegenerations(Forges)))
        .BuildServiceProvider();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private FileSdkRepositories Repositories => new(folder);

    private FileSdkContractImports Journal => new(folder, TimeProvider.System);

    private ForgeTrustJournal Organisations => new(new FileForgeTrustLines(folder));

    private PipelineTrustJournal Trust => new(new FilePipelineTrustLines(folder));

    private Dictionary<Forge, ISdkContractForge> Forges => new() { [Forge.AzureDevOps] = forge };

    private ApiDeletionJournal Deletions => new(new FileApiDeletionLines(folder));

    private SdkRepositoriesOfOwnedApis Identities => new(
        new SdkRepositoriesNotRevoked(new ForgeSdkRepositoryIdentities(Repositories, Forges), Repositories, new AccessSdkPipelineRevocations(new RevokedSdkPipelines(Trust))),
        new UnownedOrDeletedApis(new UnownedApis(catalogue), Deletions));

    private ForgeSdkContractOrigins Origins => new(Forges, apis, new ContractIdentities(new YamlContractShapes()));

    private CatalogueSdkContractsInForce InForce => new(new ContractsInForce(new CatalogueWithoutDeleted(catalogue, Deletions), new KeptReviews(), Mocks));

    public void Dispose()
    {
        services.Dispose();
        issuers.Dispose();
        Directory.Delete(folder, recursive: true);
    }

    [Given(@"^l'API acme-payments en version 2\.3\.0, propriété de payments-team, importée de contoso/payments/acme-payments-contract$")]
    public void AcmePaymentsImported() => forge.Merge(Commit("2.3.0"), TextOf("2.3.0"));

    [Given(@"^contoso/payments/acme-payments-sdk-dotnet donné comme dépôt SDK \.NET d'acme-payments, autonome sur le contrat 2\.3\.0$")]
    public Task TheSdkRepository() => Repositories.RecordAsync(new SdkRepositoryId(Guid.NewGuid()), new SdkRepository(Target, Sdk).GivenBy(new SdkGift("Thomas", PassedAt)), Token);

    [Given(@"^Thomas donne de nouveau contoso/payments/acme-payments-sdk-dotnet comme dépôt SDK d'acme-payments$")]
    public Task GivenAgain() => Repositories.GiveAgainAsync(new SdkRepositoryId(Guid.NewGuid()), new SdkRepository(Target, Sdk).GivenBy(new SdkGift("Thomas", PassedAt.AddHours(2))), Token);

    [Given(@"^Thomas a déclaré l'organisation (contoso|fabrikam)$")]
    [When(@"^Thomas déclare de nouveau l'organisation (contoso)$")]
    public Task Declared(string name) => DecidesAsync(held => held.Declare(
        new ForgeOrganisation(ForgeOrganisationId.Read(name == "contoso" ? Contoso : Fabrikam)!, ForgeOrganisationName.Named(name)!), By("Thomas")));

    [When(@"^Thomas retire l'organisation contoso$")]
    public Task Withdrawn() => DecidesAsync(held => held.Withdraw(ForgeOrganisationId.Read(Contoso)!, By("Thomas")));

    [Given(@"^Foundry a déjà suivi le contrat 2\.3\.0$")]
    public async Task AlreadyFollowed()
    {
        await ImportAsync("2.3.0");
        Assert.Null(refusal);
        forge.Started.Clear();
    }

    [Given(@"^le contrat ([\d.]+) mergé dans contoso/payments/acme-payments-contract au commit (\w+)$")]
    public void Merged(string version, string commit) => forge.Merge(Commit(commit), TextOf(version));

    [Given(@"^Azure DevOps refuse les lancements$")]
    public void TheForgeRefuses() => forge.Refusing = true;

    [Given(@"^Foundry a suivi le contrat ([\d.]+) de contoso/payments/acme-payments-contract au commit (\w+)$")]
    public async Task Followed(string version, string commit)
    {
        Merged(version, commit);
        await ImportAsync(version);
    }

    [Given(@"^Foundry importe acme-payments ([\d.]+)$")]
    [When(@"^Foundry importe acme-payments ([\d.]+)$")]
    public async Task ImportAsync(string version)
    {
        apis.Api = ApiIdentity.Of("acme-payments", version);
        catalogue.Catalogue = InternalCatalogue.Of(
            CatalogueEntries.Of([new CatalogueEntry(new ServedApi(apis.Api, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(PassedAt)))], []),
            new CataloguePass(PassedAt, VersionComparisons.Of([])));
        await PassAsync();
    }

    [When(@"^Foundry relit les APIs importées$")]
    public async Task PassAsync()
    {
        await using var scope = services.CreateAsyncScope();
        var follow = new FollowSdkContractsUseCase(
            Repositories, new SdkContractSourcesOfAPass(InForce, Origins, Identities, searches), Journal, scope.ServiceProvider.GetRequiredService<IDomainEventPublisher>());
        refusal = await Record.ExceptionAsync(() => follow.HandleAsync(new FollowSdkContractsCommand(PassId.New()), Token));
        Assert.Null(refusal);
    }

    [Given(@"^Inès a révoqué le pipeline de contoso/payments/acme-payments-sdk-dotnet pour acme-payments$")]
    public Task Revoked() => Trust.RecordAsync(new RoleDecisionId(Guid.NewGuid()),
        held => held.With([new SdkPipeline(SdkAccess, By("Thomas"))]).Revoke(SdkAccess, new RoleTrace("Inès", PassedAt.AddHours(1))), Token);

    [Given(@"^contoso/payments/acme-payments-sdk-dotnet est supprimé, puis recréé sous le même nom$")]
    public void AnotherRepository() => forge.Sdk = CreatedAgain;

    [Given(@"^Nadia a supprimé acme-payments du catalogue$")]
    public async Task Deleted()
    {
        await DecidesAsync((held, by) => held.Delete(Target.Api, ApiOwner.Of([new TeamSpaceId("payments-team")]), new OutsideReaders([], []), by));
        forge.Asked = 0;
    }

    [When(@"^Nadia rétablit acme-payments$")]
    public Task Restored() => DecidesAsync((held, by) => held.Restore(Target.Api, ApiOwner.Of([new TeamSpaceId("payments-team")]), new OutsideReaders([], []), by));

    [Given(@"^le pipeline de payments/acme-payments-sdk-dotnet a reçu le contrat du commit (\w+)$")]
    public async Task HasReceived(string commit)
    {
        await AsksAsync(Contoso, Pipeline, commit);
        ItReceivesTheBytes();
    }

    [When(@"^(?:le pipeline de payments/acme-payments-sdk-dotnet|le même jeton) demande (?:de nouveau )?le contrat du commit (\w+)$")]
    public Task TheRepositoryAsks(string commit) => AsksAsync(Contoso, Pipeline, commit);

    [When(@"^le pipeline du même dépôt, d'une autre organisation, demande le contrat du commit (\w+)$")]
    public Task AnotherOrganisationAsks(string commit) => AsksAsync(Fabrikam, Pipeline with { RepositoryId = SdkRepositoryIdentity.In(Fabrikam, AzureRepos.SdkId) }, commit);

    [When(@"^le pipeline de payments/acme-payments-sdk-dotnet, créé à la main sur sa branche par défaut, demande le contrat du commit (\w+)$")]
    public Task AnotherPipelineAsks(string commit) => AsksAsync(Contoso, Pipeline with { Trigger = PipelineTrigger.OfPipeline("refs/heads/main", "9") }, commit);

    [When(@"^le pipeline du nouveau dépôt demande le contrat du commit (\w+)$")]
    public Task TheNewRepositoryAsks(string commit) => AsksAsync(Contoso, Pipeline with { RepositoryId = InContoso(CreatedAgain) }, commit);

    [When(@"^le pipeline de checkout/order-web demande le contrat du commit (\w+)$")]
    public Task OrderWebAsks(string commit) => AsksAsync(Contoso, Pipeline with { RepositoryId = InContoso(OrderWeb) }, commit);

    [When(@"^le pipeline de payments/acme-payments-sdk-dotnet, (sur une autre branche|sur un tag du nom de sa branche par défaut|pour une pull request) demande le contrat du commit (\w+)$")]
    public Task AnotherRunAsks(string run, string commit) => AsksAsync(Contoso, Pipeline with
    {
        Trigger = PipelineTrigger.OfPipeline(run switch
        {
            "sur une autre branche" => "refs/heads/feature",
            "sur un tag du nom de sa branche par défaut" => "refs/tags/main",
            _ => "refs/pull/7/merge",
        }, AzureRepos.Pipeline),
    }, commit);

    [Then(@"^Foundry lance une fois le pipeline de contoso/payments/acme-payments-sdk-dotnet pour acme-payments ([\d.]+) avec « (\S+) @ (\w+) »$")]
    public void StartedOnce(string version, string repository, string commit)
    {
        var (started, contract) = Assert.Single(forge.Started);
        Assert.Equal((Sdk, version, new ContractReference(new RepositoryName(Forge.AzureDevOps, repository), new ContractCommit(Commit(commit)))),
            (started.Repository, contract.Version.Value, contract.Origin.Reference));
    }

    [Then(@"^Foundry lance le pipeline de contoso/payments/acme-payments-sdk-dotnet pour acme-payments ([\d.]+)$")]
    public void StartedLast(string version) => Assert.Equal((Sdk, version), (forge.Started[^1].Repository.Repository, forge.Started[^1].Contract.Version.Value));

    [Then(@"^Azure DevOps n'a pas été interrogé depuis la suppression$")]
    public void NeverAsked() => Assert.Equal(0, forge.Asked);

    [Then(@"^Foundry ne lance aucun pipeline$")]
    public void NothingStarted() => Assert.Empty(forge.Started);

    [Then(@"^le pipeline de payments/acme-payments-sdk-dotnet lit que la dernière version importée est ([\d.]+), de (\S+) @ (\w+)$")]
    public async Task ItReads(string version, string repository, string commit)
    {
        await IdentifiedAsync(Contoso);
        var read = await new ReadSdkContractUseCase(Identities, SignedInUser.MemberOf(), new Nobody(), Journal, InForce).HandleAsync(new ReadSdkContractQuery(Target, Pipeline), Token);
        Assert.Equal((version, repository, Commit(commit)), (read.Version, read.Repository, read.Commit));
    }

    [Then(@"^il reçoit les octets du fichier de ce commit$")]
    public void ItReceivesTheBytes()
    {
        Assert.Null(refusal);
        Assert.Equal(forge.Files[Commit(asked)], received);
    }

    [Then(@"^Foundry refuse : le contrat d'acme-payments est réservé au pipeline de son dépôt SDK et à son équipe$")]
    public void RefusedAsReserved() => Assert.Equal(Target.Api, Assert.IsType<SdkContractReservedException>(refusal).Api);

    [Then(@"^le journal de Foundry garde ce que son jeton nommait, à côté du dépôt attendu$")]
    public void ToldWithTheRepositoryExpected() => Assert.Equal(
        new SdkRunRefused(asking!, new SdkRepositoryIdentity(InContoso(AzureRepos.SdkId), new RegenerationBranch("main", AzureRepos.Pipeline))), Assert.IsType<SdkContractReservedException>(refusal).Refused);

    [Then(@"^le journal de Foundry garde ce que son jeton nommait, sans dépôt attendu$")]
    public void ToldWithoutRepository() => Assert.Equal(new SdkRunRefused(asking!, null), Assert.IsType<SdkContractReservedException>(refusal).Refused);

    [Then(@"^Foundry refuse : l'organisation de ce pipeline n'est pas déclarée$")]
    public void RefusedAsNotDeclared() => Assert.IsType<PipelineIssuerNotTrustedException>(refusal);

    [Then(@"^il ne reçoit aucun octet du contrat$")]
    public void NothingReceived() => Assert.Null(received);

    private async Task AsksAsync(string organisation, PipelineRun run, string commit)
    {
        (asked, asking, received) = (commit, run, null);
        refusal = await Record.ExceptionAsync(async () =>
        {
            Assert.Equal(organisation, (await IdentifiedAsync(organisation)).Text);
            received = (await new ReadSdkContractFileUseCase(Identities, SignedInUser.MemberOf(), new Nobody(), Journal, Origins)
                .HandleAsync(new ReadSdkContractFileQuery(Target, run, new ContractReference(RepositoryName.Written("contoso/payments/acme-payments-contract"), new ContractCommit(Commit(commit)))), Token)).Content.ToArray();
        });
    }

    /// <summary>The organisation whose issuer the token of the pipeline names.</summary>
    private Task<ForgeOrganisationId> IdentifiedAsync(string organisation) =>
        new IdentifyPipelineIssuerUseCase(Organisations, issuers).HandleAsync(new IdentifyPipelineIssuerQuery(Platform + organisation), Token);

    private Task DecidesAsync(Func<Foundry.Domain.Access.TrustedForges, ForgeTrustDecision> decide) => Organisations.RecordAsync(new RoleDecisionId(Guid.NewGuid()), decide, Token);

    private Task DecidesAsync(Func<Foundry.Domain.Catalogue.ApiDeletions, ApiDeletionTrace, ApiDeletionDecision> decide) =>
        Deletions.RecordAsync(new ApiDeletionDecisionId(Guid.NewGuid()), (held, _) => Task.FromResult(decide(held, new ApiDeletionTrace("Nadia", PassedAt))), Token);

    private static string InContoso(string repository) => SdkRepositoryIdentity.In(Contoso, repository);

    private static RoleTrace By(string person) => new(person, PassedAt);

    /// <summary>The commit whose short identifier or whose version this is.</summary>
    private static string Commit(string text) => text.Replace(".", string.Empty, StringComparison.Ordinal).PadRight(40, '0');

    private static byte[] TextOf(string version) => Encoding.UTF8.GetBytes(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ClientGeneration", "reference", "acme-payments-2.3.0.yaml")).Replace("version: \"2.3.0\"", $"version: \"{version}\"", StringComparison.Ordinal));

    /// <summary>No person asks in these scenarios.</summary>
    private sealed class Nobody : ISdkApiOwners
    {
        public Task<TeamSpaceId?> OwnerTeamOfAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class Kept : IKeptCatalogueGateway
    {
        public InternalCatalogue? Catalogue { get; set; }

        public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(Catalogue);
    }

    /// <summary>The SDK repository, whose default branch stays on the contract 2.3.0.</summary>
    private sealed class OnTheFirstContract : ISdkRepositoryStatesGateway
    {
        public Task<SdkRepositoryState> StateOfAsync(SdkRepository repository, CancellationToken cancellationToken) => Task.FromResult(SdkRepositoryState.Autonomous(new ApiVersion("2.3.0")));

        public Uri AddressOf(RepositoryName repository) => throw new NotSupportedException();
    }

    /// <summary>The API as Microcks imports it from Azure Repos, its repository bound to payments-team.</summary>
    private sealed class ImportedApis : IDesignOwnedApis
    {
        public ApiIdentity Api { get; set; } = ApiIdentity.Of("acme-payments", "2.3.0");

        public ValueTask<IReadOnlyList<PublishedOwnedApi>> ImportedAsync(CancellationToken cancellationToken) => ValueTask.FromResult<IReadOnlyList<PublishedOwnedApi>>(
            [new PublishedOwnedApi(Api, ApiOwner.Of([new TeamSpaceId("payments-team")]), [], PublishedApiProtocol.Rest, PassedAt, [Contract]) { ContractFiles = [new PublishedContractFile(Contract, ContractPath, "main")] }]);

        public ValueTask<IReadOnlyList<PublishedOwnedApi>> ServedAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<ApiOwner> OfRepositoryAsync(RepositoryName repository, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    /// <summary>Azure DevOps: the commits of the contract, the most recent first, and the pipeline it was asked to run, or refusing to.</summary>
    private sealed class AzureRepos : ISdkContractForge
    {
        public const string SdkId = "3f0e7a7c-2f7b-4c55-9d0b-6a51c1f0a2d8";
        public const string Pipeline = "7";

        private readonly List<string> commits = [];

        public Dictionary<string, byte[]> Files { get; } = [];

        public List<(SdkRepository Repository, ContractRevision Contract)> Started { get; } = [];

        public bool Refusing { get; set; }

        /// <summary>How many times it was asked anything.</summary>
        public int Asked { get; set; }

        /// <summary>The identifier of the repository that holds the name of the SDK repository.</summary>
        public string Sdk { get; set; } = SdkId;

        public void Merge(string commit, byte[] contract)
        {
            commits.Insert(0, commit);
            Files[commit] = contract;
        }

        public Task<IReadOnlyList<ContractCommit>> CommitsOfAsync(ContractSource source, string? revision, CancellationToken cancellationToken) =>
            Answer<IReadOnlyList<ContractCommit>>((source.Repository, source.Path.Value, revision) == (Contract, ContractPath, "main") ? [.. commits.Select(commit => new ContractCommit(commit))] : []);

        public Task<byte[]?> FileAtAsync(ContractOrigin origin, CancellationToken cancellationToken) => Answer(Files.GetValueOrDefault(origin.Commit.Value));

        public Task StartAsync(SdkRepository repository, ContractRevision contract, CancellationToken cancellationToken)
        {
            Asked++;
            if (Refusing)
            {
                throw new SdkPipelineRefusedException(repository.Repository);
            }

            Started.Add((repository, contract));
            return Task.CompletedTask;
        }

        public Task<SdkRepositoryIdentity?> IdentityOfAsync(RepositoryName repository, CancellationToken cancellationToken) =>
            Answer(repository == SdkRegenerationAzureDevOpsSteps.Sdk ? new SdkRepositoryIdentity(InContoso(Sdk), new RegenerationBranch("main", Pipeline)) : null);

        private Task<T> Answer<T>(T held)
        {
            Asked++;
            return Task.FromResult(held);
        }
    }
}
