// Bindings of api-client-generation.feature: the plan of the typed client of an API (EP-004-S02, FR-401, FR-410), at the
// use-case level. PlanApiClientUseCase reads the version Foundry pins (the real PinnedKiota, embedded from
// .config/dotnet-tools.json), the version of Kiota installed (a double), and the contract the catalogue of the instance
// serves to Karim: the double of the instance answers through ReadClientContractUseCase, the use case behind
// GET /api/portal/apis/{name}/client-contract, over the catalogue the last pass kept (in memory), the text Microcks holds
// (tests/Resources/reference/kiota-client) and the real YAML adapter that puts the mock as its only server. Kiota itself,
// the command line and the Native AOT publication are proven by Foundry.IntegrationTest (Cli/ClientGenerateTests).
using System.Diagnostics.CodeAnalysis;
using Foundry.Application.Catalogue;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.Catalogue;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ClientGeneration;
using Reqnroll;
using YamlDotNet.RepresentationModel;
using Foundry.UnitTest.Authorization;

namespace Foundry.UnitTest.ClientGeneration;

[Binding]
[Scope(Tag = "client-generation")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ApiClientGenerationSteps
{
    private static readonly string Contracts = Path.Combine(AppContext.BaseDirectory, "ClientGeneration", "reference");

    private static readonly DateTimeOffset PassedAt = new(2026, 12, 8, 9, 0, 0, TimeSpan.Zero);

    private readonly List<CatalogueEntry> entries = [];
    private readonly InstalledKiota installed = new();
    private readonly CatalogueInstance instance;
    private Uri? mocks;
    private ApiClientPlanViewModel? plan;
    private Exception? refusal;

    public ApiClientGenerationSteps()
    {
        instance = new CatalogueInstance(() => new ReadClientContractUseCase(
            new KeptCatalogue(InternalCatalogue.Of(entries, PassedAt)), new MicrocksTexts(), new YamlMockServedContracts(), mocks, SignedInUser.MemberOf()));
    }

    [Given(@"^le catalogue tient acme-payments en version 2\.3\.0 avec 14 opérations, son mock à « ([^»]+) »$")]
    public void TheCatalogueHoldsAcmePayments(string microcks)
    {
        mocks = new Uri(microcks);
        entries.Add(new CatalogueEntry(new ServedApi(ApiIdentity.Of("acme-payments", "2.3.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(PassedAt))));
    }

    [Given(@"^le catalogue tient shipping-api dont le contrat n'est que proposé d'après son trafic$")]
    public void TheCatalogueHoldsAProposedContract() =>
        entries.Add(CatalogueEntry.WithoutContract(
            new ServedApi(ApiIdentity.Of("shipping-api", "0.1.0"), ApiProtocol.Rest),
            ApiOwner.Of([new TeamSpaceId("shipping-team")]),
            new ContractProposal(
                new Foundry.Domain.Catalogue.ProposalReview(ProposalReviewState.InReview, new ReviewDates(PassedAt.AddDays(-3), null)),
                new ProposedShape([new ShapeOperation(new ShapeRoute("GET", "/shipments"), [])]))));

    [Given(@"^Kiota est installé à la version épinglée par Foundry$")]
    public void KiotaIsInstalledAtThePinnedVersion() => installed.Version = new PinnedKiota().Generator().Version;

    [Given(@"^Kiota n'est pas installé$")]
    public void KiotaIsNotInstalled() => installed.Version = null;

    [Given(@"^Kiota est installé à la version « ([^»]+) »$")]
    public void KiotaIsInstalledAt(string version) => installed.Version = GeneratorVersion.Of(version);

    [When(@"^Karim prépare le client « ([^»]+) » en « ([^»]+) »$")]
    public async Task KarimPlansTheClient(string api, string language)
    {
        try
        {
            plan = await Planning().HandleAsync(new PlanApiClientQuery(new ApiName(api), language), TestContext.Current.CancellationToken);
        }
        catch (Exception refused) when (refused is not Xunit.Sdk.XunitException)
        {
            refusal = refused;
        }
    }

    [Then(@"^Kiota reçoit le contrat 2\.3\.0 d'acme-payments et ses 14 opérations$")]
    public void KiotaReceivesTheContract()
    {
        Assert.Null(refusal);
        Assert.Equal(ApiIdentity.Of("acme-payments", "2.3.0"), Plan().Api);
        Assert.Equal(14, Plan().Contract.Split('\n').Count(line => line.TrimStart().StartsWith("operationId: ", StringComparison.Ordinal)));
    }

    [Then(@"^le seul serveur de ce contrat est le mock « ([^»]+) »$")]
    public void TheOnlyServerIsTheMock(string mock)
    {
        var contract = new YamlStream();
        contract.Load(new StringReader(Plan().Contract));
        var servers = (YamlSequenceNode)((YamlMappingNode)contract.Documents[0].RootNode).Children[new YamlScalarNode("servers")];
        Assert.Equal([mock], servers.Children.Select(server => ((YamlScalarNode)((YamlMappingNode)server).Children[new YamlScalarNode("url")]).Value));
        Assert.Single(Plan().Contract.Split('\n'), line => line.TrimStart().StartsWith("servers:", StringComparison.Ordinal));
        Assert.DoesNotContain("payments.acme.internal", Plan().Contract, StringComparison.Ordinal);
    }

    [Then(@"^le client s'appelle « ([^»]+) », dans l'espace de noms « ([^»]+) », écrit dans « ([^»]+) »$")]
    public void TheClientIsNamed(string className, string space, string folder)
    {
        Assert.Equal((className, space, folder, "csharp"), (Plan().ClassName, Plan().Namespace, Plan().Folder, Plan().Language));
        Assert.Equal(new PinnedKiota().Generator().Version.Value, Plan().GeneratorVersion);
    }

    [Then(@"^la préparation est refusée comme celle du client « ([^»]+) »$")]
    public async Task RefusedAsTheOther(string other)
    {
        var refused = Assert.IsType<ApiNotInCatalogueException>(refusal);
        var nonexistent = await Assert.ThrowsAsync<ApiNotInCatalogueException>(() =>
            Planning().HandleAsync(new PlanApiClientQuery(new ApiName(other), "csharp"), TestContext.Current.CancellationToken));
        Assert.Equal(nonexistent.Message, refused.Message);
        Assert.Null(plan);
    }

    [Then(@"^la préparation est refusée en nommant la version de Kiota épinglée par Foundry$")]
    public void RefusedNamingThePinnedVersion()
    {
        var missing = Assert.IsType<ClientGeneratorMissingException>(refusal);
        Assert.Equal(new PinnedKiota().Generator().Version, missing.Expected);
        Assert.Equal(installed.Version, missing.Installed);
    }

    [Then(@"^le contrat d'acme-payments n'est pas demandé au catalogue$")]
    public void TheContractIsNotAsked()
    {
        Assert.Equal(0, instance.Asked);
        Assert.Null(plan);
    }

    [Then(@"^la préparation est refusée : le langage « ([^»]+) » n'est pas encore disponible, seuls « ([^»]+) » sont livrés$")]
    public void RefusedLanguage(string language, string delivered)
    {
        var refused = Assert.IsType<ClientLanguageNotAvailableException>(refusal);
        Assert.Equal((language, delivered), (refused.Language, string.Join(", ", refused.Delivered.Select(one => one.Value))));
    }

    [Then(@"^la préparation est refusée : le contrat de « ([^»]+) » n'est que proposé$")]
    public void RefusedProposedContract(string api) =>
        Assert.Equal(new ApiName(api), Assert.IsType<ContractOnlyProposedException>(refusal).Api);

    [Then(@"^le client de l'API « ([^»]+) » s'appelle « ([^»]+) » dans l'espace de noms « ([^»]+) »$")]
    public void TheClientOfTheApiIsNamed(string api, string className, string space)
    {
        var name = ClientName.Of(new ApiName(api));
        Assert.Equal((className, space, "src/Generated/" + space), (name.ClassName, name.Namespace, name.Folder));
    }

    [Then(@"^le client Python de l'API « ([^»]+) » s'appelle « ([^»]+) » dans le paquet « ([^»]+) »$")]
    public void ThePythonClientOfTheApiIsNamed(string api, string className, string package)
    {
        var name = ClientName.Of(new ApiName(api), ClientLanguage.Python);
        Assert.Equal((className, package, "src/generated/" + package), (name.ClassName, name.Value, name.Folder));
    }

    [Then(@"^le client Java de l'API « ([^»]+) » s'appelle « ([^»]+) » dans le paquet « ([^»]+) »$")]
    public void TheJavaClientOfTheApiIsNamed(string api, string className, string package)
    {
        var name = ClientName.Of(new ApiName(api), ClientLanguage.Java);
        Assert.Equal((className, package, "src/main/java/" + package.Replace('.', '/')), (name.ClassName, name.Namespace, name.Folder));
    }

    private PlanApiClientUseCase Planning() => new(new PinnedKiota(), installed, instance, new NoLock(), new NoGoModule());

    private ApiClientPlanViewModel Plan() => plan ?? throw new InvalidOperationException("no plan: " + refusal);

    /// <summary>Kiota as the PATH of Karim's machine holds it: at a version, or none.</summary>
    private sealed class InstalledKiota : IInstalledClientGeneratorGateway
    {
        public GeneratorVersion? Version { get; set; }

        public Task<GeneratorVersion?> VersionAsync(CancellationToken cancellationToken) => Task.FromResult(Version);
    }

    /// <summary>The Foundry instance, answering the contract of an API as its endpoint does, through the use case behind it.</summary>
    private sealed class CatalogueInstance(Func<ReadClientContractUseCase> read) : IClientContractsGateway
    {
        public Task<OfferedLanguages> OfferedAsync(CancellationToken cancellationToken) => Task.FromResult(OfferedLanguages.All);

        public int Asked { get; private set; }

        public async Task<ServedClientContract?> ServedAsync(ApiName api, ApiVersion? version, CancellationToken cancellationToken)
        {
            Asked++;
            var served = await read().HandleAsync(new ReadClientContractQuery(api) { Version = version }, cancellationToken);
            return new ServedClientContract(served.Api, served.Content, new ClientOperations([]));
        }
    }

    /// <summary>A repository that is no Go module.</summary>
    private sealed class NoGoModule : IGoModulesGateway
    {
        public Task<GoModule?> ModuleAsync(CancellationToken cancellationToken) => Task.FromResult<GoModule?>(null);
    }

    /// <summary>A repository whose client has no lock of Kiota yet.</summary>
    private sealed class NoLock : IClientLocksGateway
    {
        public Task<ClientLock?> LockOfAsync(ClientName client, CancellationToken cancellationToken) => Task.FromResult<ClientLock?>(null);
    }

    private sealed class KeptCatalogue(InternalCatalogue catalogue) : IKeptCatalogueGateway
    {
        public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult<InternalCatalogue?>(catalogue);
    }

    /// <summary>Microcks, holding the text of acme-payments 2.3.0 only.</summary>
    private sealed class MicrocksTexts : IApiContractTextsGateway
    {
        public ValueTask<ImportedContractText?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromResult(api == ApiIdentity.Of("acme-payments", "2.3.0")
                ? new ImportedContractText("acme-payments-2.3.0.yaml", File.ReadAllText(Path.Combine(Contracts, "acme-payments-2.3.0.yaml")))
                : null);

        public ValueTask<CatalogueOperationDescription?> OperationsAsync(string content, CancellationToken cancellationToken) =>
            ValueTask.FromResult<CatalogueOperationDescription?>(null);

        public ValueTask<CatalogueOperationDescription?> EventOperationsAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromResult<CatalogueOperationDescription?>(null);
    }
}
