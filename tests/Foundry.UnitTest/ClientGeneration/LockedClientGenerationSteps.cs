// Bindings of locked-client-generation.feature, python-client-generation.feature, java-client-generation.feature and kiota-languages-client-generation.feature: the plan of the typed client of the operations a person calls, fixed by the
// lock Kiota writes (EP-004-S04, FR-401, FR-405), at the use-case level. PlanApiClientUseCase reads the pinned Kiota (the real
// PinnedKiota), the Kiota installed (a double), the lock of the repository through the real adapter over a temporary
// checkout-service folder, and the contract the instance serves: the double of the instance answers through
// ReadClientContractUseCase over the catalogue the last pass kept, the texts Microcks holds (acme-payments 2.3.0 and 2.4.0,
// tests/Resources/reference/kiota-client), the versions the pull requests propose, and the real adapters that aim the
// contract at the mock and read its operations.
// Kiota itself, the command line and the byte-for-byte reproduction are proven by Foundry.IntegrationTest
// (Cli/LockedClientGenerateTests).
using System.Diagnostics.CodeAnalysis;
using Foundry.Application.Catalogue;
using Foundry.Application.ClientGeneration;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Catalogue;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.UnitTest.Authorization;
using Reqnroll;

namespace Foundry.UnitTest.ClientGeneration;

[Binding]
[Scope(Tag = "locked-client-generation")]
[Scope(Tag = "python-client-generation")]
[Scope(Tag = "java-client-generation")]
[Scope(Tag = "kiota-languages-client-generation")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class LockedClientGenerationSteps : IDisposable
{
    private static readonly string Contracts = Path.Combine(AppContext.BaseDirectory, "ClientGeneration", "reference");

    /// <summary>The folder of the client of acme-payments, by its language as a lock names it.</summary>
    private static readonly Dictionary<string, string> Folders = new()
    {
        ["Python"] = "src/generated/acme_payments",
        ["Java"] = "src/main/java/generated/acmepayments",
        ["TypeScript"] = "src/api/generated/acmePayments",
        ["Go"] = "internal/generated/acmepayments",
        ["PHP"] = "generated/AcmePayments",
        ["Ruby"] = "lib/generated/acme_payments",
        ["Dart"] = "lib/src/generated/acme_payments",
    };

    private static readonly DateTimeOffset PassedAt = new(2026, 12, 21, 9, 0, 0, TimeSpan.Zero);

    private static readonly Uri Mocks = new("https://microcks.acme.test");

    private readonly DirectoryInfo repository = Directory.CreateTempSubdirectory("checkout-service-");
    private readonly InstalledKiota installed = new();
    private readonly CatalogueInstance instance;
    private readonly List<VersionComparison> proposals = [];
    private string inForce = "2.3.0";
    private ApiClientPlanViewModel? plan;
    private Exception? refusal;

    public LockedClientGenerationSteps()
    {
        instance = new CatalogueInstance(() => new ReadClientContractUseCase(
            new KeptCatalogue(Pass(inForce, proposals).RememberingInForce(Pass("2.3.0", []).RememberingInForce(null))),
            new MicrocksTexts(), new YamlMockServedContracts(), Mocks, SignedInUser.MemberOf()));
    }

    public void Dispose() => repository.Delete(recursive: true);

    [Given(@"^le catalogue tient acme-payments en vigueur en version 2\.3\.0$")]
    public void TheCatalogueHoldsAcmePayments() => inForce = "2.3.0";

    [Given(@"^Kiota est installé à la version épinglée par Foundry$")]
    public void KiotaIsInstalledAtThePinnedVersion() => installed.Version = new PinnedKiota().Generator().Version;

    [Given(@"^le dépôt checkout n'a pas de verrou pour acme-payments$")]
    public void NoLock() => Assert.False(File.Exists(LockPath()));

    [Given(@"^le dépôt checkout n'a pas de verrou (Python|Java|TypeScript|Go|PHP|Ruby|Dart) pour acme-payments$")]
    public void NoLockIn(string language) => Assert.False(File.Exists(Path.Combine(repository.FullName, Folders[language], "kiota-lock.json")));

    [Given(@"^le verrou (Python|Java|TypeScript|Go|PHP|Ruby|Dart) du dépôt checkout désigne « ([^»]+) » avec le filtre « ([^»]+) »$")]
    public void TheLockInThatLanguageNames(string language, string location, string filter) =>
        WriteLock(Folders[language], language, location, filter, null, new PinnedKiota().Generator().Version.Value);

    [Given(@"^le go\.mod du dépôt checkout contient « ([^»]+) »$")]
    public void TheGoModHolds(string line) => File.WriteAllText(Path.Combine(repository.FullName, "go.mod"), "// checkout service\n\n" + line.Replace('⏎', '\n') + "\n\ngo 1.26\n");

    [Given(@"^le dépôt checkout n'a pas de go\.mod$")]
    public void NoGoMod() => File.Delete(Path.Combine(repository.FullName, "go.mod"));

    [Given(@"^le dossier « ([^»]+) » tient un client écrit par Kiota en « ([^»]+) »$")]
    public void TheFolderHoldsAClientIn(string folder, string language) =>
        WriteLock(folder, language, "../contract.yaml", "/payments/{paymentId}/refunds#POST", null, new PinnedKiota().Generator().Version.Value);

    [Given(@"^le verrou du dépôt checkout désigne « ([^»]+) » avec le filtre « ([^»]+) »$")]
    public void TheLockNames(string location, string filter) => TheLockNamesAndExcludes(location, filter, null);

    [Given(@"^le verrou du dépôt checkout, écrit par Kiota ([0-9.]+), désigne « ([^»]+) » avec le filtre « ([^»]+) »$")]
    public void TheLockWrittenByKiotaNames(string kiota, string location, string filter) => WriteLock(location, filter, null, kiota);

    [Given(@"^le verrou du dépôt checkout désigne « ([^»]+) » avec le filtre « ([^»]+) » et l'exclusion « ([^»]+) »$")]
    public void TheLockNamesAndExcludes(string location, string filter, string? excluded) =>
        WriteLock(location, filter, excluded, new PinnedKiota().Generator().Version.Value);

    [Given(@"^une pull request ouverte propose acme-payments en version 2\.4\.0, que Microcks tient$")]
    public void APullRequestProposes240()
    {
        Propose("2.3.0", "2.4.0");
        Assert.True(File.Exists(Path.Combine(Contracts, "acme-payments-2.4.0.yaml")));
    }

    [Given(@"^une pull request ouverte et oubliée propose encore acme-payments en version 2\.3\.0$")]
    public void AForgottenPullRequestStillProposes230() => Propose("2.2.0", "2.3.0");

    /// <summary>The catalogue a pass kept, this version in force, these versions proposed; 2.3.0 was in force before any pull request.</summary>
    private static InternalCatalogue Pass(string version, IEnumerable<VersionComparison> proposed) =>
        InternalCatalogue.Of(CatalogueEntries.Of([Entry(version)], []), new CataloguePass(PassedAt, VersionComparisons.Of(proposed)));

    private void Propose(string current, string proposed)
    {
        var repository = new RepositoryName(Forge.GitHub, "acme/payments-contracts");
        proposals.Add(new VersionComparison(
            new ComparisonSubject(new ApiName("acme-payments"), new ProposingPullRequest(
                new PullRequestKey(repository, new PullRequestNumber(42)),
                new PullRequestHead(new Uri("https://github.com/acme/payments-contracts/pull/42"), new CommitId("a1b2c3d")))),
            new ComparisonOutcome(
                new ComparisonBasis(new ComparedVersions(new ApiVersion(current), new ApiVersion(proposed)),
                    new ComparisonPrint(new OperationsPrint("print-" + current), new OperationsPrint("print-" + proposed))),
                new ComparisonFindings(ComparisonState.ProposedAt(PassedAt), ChangedOperations.Of([])))));
    }

    [Given(@"^une fusion a laissé des marques de conflit dans le verrou du dépôt checkout$")]
    public void AMergeLeftTheLockInConflict()
    {
        TheLockNames("../AcmePayments-2.3.0.openapi.yaml", "/payments/{paymentId}/refunds#POST");
        File.WriteAllText(LockPath(), "<<<<<<< HEAD\n" + File.ReadAllText(LockPath()) + "\n=======\n{}\n>>>>>>> main\n");
    }

    private void WriteLock(string location, string filter, string? excluded, string kiota) =>
        WriteLock("src/Generated/AcmePayments", "CSharp", location, filter, excluded, kiota);

    private void WriteLock(string folder, string language, string location, string filter, string? excluded, string kiota)
    {
        // The lock as Kiota writes it: Foundry reads its contract location and its filters, nothing else.
        var held = Directory.CreateDirectory(Path.Combine(repository.FullName, folder));
        File.WriteAllText(Path.Combine(held.FullName, "kiota-lock.json"), $$"""
            {
              "descriptionHash": "86E53860316EB628E2DFD1582A386604533B7A9D41F60B9D58DD61C6E44A29620BB9552B1A7A94DFDEF50606DC5DFD7BA307A08ECE5F97DDCA322D8C504FDAF7",
              "descriptionLocation": "{{location}}",
              "lockFileVersion": "1.0.0",
              "kiotaVersion": "{{kiota}}",
              "clientClassName": "AcmePaymentsClient",
              "clientNamespaceName": "{{Path.GetFileName(folder)}}",
              "language": "{{language}}",
              "includePatterns": [
                "{{filter}}"
              ],
              "excludePatterns": [{{(excluded is null ? string.Empty : "\"" + excluded + "\"")}}]
            }
            """);
    }

    [Given(@"^le contrat en vigueur d'acme-payments est passé en version 2\.4\.0, qui ajoute refundReference à refunds\.create$")]
    public void TheContractInForceIs240() => inForce = "2.4.0";

    [When(@"^(?:Karim|Sofia) prépare le client « ([^»]+) » en « ([^»]+) »$")]
    public Task Plans(string api, string language) => PlanAsync(new PlanApiClientQuery(new ApiName(api), language));

    [When(@"^Karim prépare le client « ([^»]+) » en « ([^»]+) » avec les opérations « ([^»]+) »$")]
    public Task PlansOperations(string api, string language, string operations) =>
        PlanAsync(new PlanApiClientQuery(new ApiName(api), language) { Operations = [operations] });

    [When(@"^Karim met à jour le client « ([^»]+) » en « ([^»]+) »$")]
    public Task Updates(string api, string language) =>
        PlanAsync(new PlanApiClientQuery(new ApiName(api), language) { Update = true });

    [When(@"^Karim met à jour le client « ([^»]+) » en « ([^»]+) » avec les opérations « ([^»]+) »$")]
    public Task UpdatesOperations(string api, string language, string operations) =>
        PlanAsync(new PlanApiClientQuery(new ApiName(api), language) { Operations = [operations], Update = true });

    [Then(@"^Kiota reçoit le contrat ([0-9.]+) d'acme-payments$")]
    public void KiotaReceivesTheContract(string version)
    {
        Assert.Equal(ApiIdentity.Of("acme-payments", version), Plan().Api);
        Assert.Contains("version: \"" + version + "\"", Plan().Contract, StringComparison.Ordinal);
    }

    [Then(@"^Kiota reçoit le contrat ([0-9.]+) d'acme-payments, (sans|avec) refundReference$")]
    public void KiotaReceivesTheContractWith(string version, string with)
    {
        KiotaReceivesTheContract(version);
        Assert.Equal(with == "avec", Plan().Contract.Contains("refundReference", StringComparison.Ordinal));
    }

    [Then(@"^Kiota ne génère que « ([^»]+) »$")]
    public void KiotaGeneratesOnly(string filter)
    {
        Assert.Equal([filter], Plan().IncludePaths);
        Assert.Empty(Plan().ExcludePaths);
    }

    [Then(@"^Kiota ne génère que « ([^»]+) » et « ([^»]+) »$")]
    public void KiotaGeneratesOnlyThese(string first, string second) => Assert.Equal([first, second], Plan().IncludePaths);

    [Then(@"^Kiota inclut « ([^»]+) » et exclut « ([^»]+) »$")]
    public void KiotaIncludesAndExcludes(string included, string excluded)
    {
        Assert.Equal([included], Plan().IncludePaths);
        Assert.Equal([excluded], Plan().ExcludePaths);
    }

    [Then(@"^Kiota génère toutes les opérations$")]
    public void KiotaGeneratesEverything()
    {
        Assert.Empty(Plan().IncludePaths);
        Assert.Empty(Plan().ExcludePaths);
    }

    [Then(@"^Kiota lit le contrat dans « ([^»]+) »$")]
    public void KiotaReadsTheContractAt(string file) => Assert.Equal(file, Plan().ContractFile);

    [Then(@"^Kiota écrit en « ([^»]+) » la classe « ([^»]+) » du paquet « ([^»]+) » dans « ([^»]+) »$")]
    public void KiotaWritesTheClass(string language, string className, string package, string folder) =>
        Assert.Equal((language, className, package, folder), (Plan().Language, Plan().ClassName, Path.GetFileName(Plan().Folder), Plan().Folder));

    [Then(@"^l'espace de noms confié à Kiota est (?:le chemin du paquet, )?« ([^»]+) »$")]
    public void TheNamespaceGivenToKiotaIs(string space) => Assert.Equal(space, Plan().Namespace);

    [Then(@"^les paquets à installer sont ceux que Kiota liste pour « ([^»]+) », dont « ([^»]+) »$")]
    public void ThePackagesAreThoseKiotaLists(string language, string bundle)
    {
        Assert.Equal(new PinnedKiota().PackagesOf(ClientLanguage.Of(language)), Plan().Packages);
        Assert.Contains(bundle, Plan().Packages.Select(package => package.Name));
    }

    [Then(@"^la préparation est refusée : le dossier « ([^»]+) » tient un client en « ([^»]+) »$")]
    public void RefusedClientOfAnotherLanguage(string folder, string language)
    {
        var refused = Assert.IsType<ClientOfAnotherLanguageException>(refusal);
        Assert.Equal((folder, language), (refused.Folder, refused.Found.Value));
    }

    [Then(@"^la préparation est refusée : « ([^»]+) » tient le client d'une autre API, « ([^»]+) »$")]
    public void RefusedClientOfAnotherApi(string folder, string place)
    {
        var refused = Assert.IsType<ClientOfAnotherApiException>(refusal);
        Assert.Equal((folder, place), (refused.Folder, refused.Contract.Value));
    }

    [Then(@"^la préparation est refusée en nommant les opérations inconnues « ([^»]+) »$")]
    public void RefusedNamingTheOperations(string unknown) =>
        Assert.Equal(unknown.Split(','), Assert.IsType<OperationsNotInContractException>(refusal).Operations);

    [Then(@"^rien n'est confié à Kiota$")]
    public void NothingIsHandedToKiota() => Assert.Null(plan);

    [Then(@"^la préparation est refusée : acme-payments ([0-9.]+) n'est plus servie$")]
    public void RefusedVersionNotServed(string version) =>
        Assert.Equal(ApiIdentity.Of("acme-payments", version), Assert.IsType<LockedVersionNotServedException>(refusal).Api);

    [Then(@"^Sofia est avertie que le verrou a été écrit par Kiota ([0-9.]+), que la version épinglée réécrit$")]
    public void WarnedOfTheKiotaOfTheLock(string kiota)
    {
        Assert.Equal(kiota, Plan().LockedGeneratorVersion);
        Assert.NotEqual(kiota, Plan().GeneratorVersion);
    }

    [Then(@"^Sofia n'est avertie de rien sur la version de Kiota$")]
    public void NotWarnedOfTheKiotaOfTheLock() => Assert.Null(Plan().LockedGeneratorVersion);

    [Then(@"^la préparation est refusée : le verrou « ([^»]+) » ne désigne pas un contrat servi par Foundry$")]
    public void RefusedLockNotFromFoundry(string lockFile) =>
        Assert.Equal(lockFile, Assert.IsType<ClientLockNotFromFoundryException>(refusal).Lock);

    [Then(@"^la préparation est refusée : aucun go\.mod ne nomme le module du projet$")]
    public void RefusedWithoutGoModule() => Assert.IsType<GoModuleMissingException>(refusal);

    [Then(@"^la préparation est refusée : le verrou « ([^»]+) » est illisible$")]
    public void RefusedLockUnreadable(string lockFile) =>
        Assert.Equal(lockFile, Assert.IsType<ClientLockUnreadableException>(refusal).Lock);

    [Then(@"^la préparation est refusée : le contrat n'a plus « ([^»]+) », que garde le verrou$")]
    public void RefusedNamingTheLockedOperations(string filter) =>
        Assert.Equal([filter], Assert.IsType<LockedOperationsNotInContractException>(refusal).Filters);

    private async Task PlanAsync(PlanApiClientQuery query)
    {
        try
        {
            plan = await new PlanApiClientUseCase(new PinnedKiota(), installed, instance, new KiotaLockFiles(repository.FullName), new GoModFile(repository.FullName))
                .HandleAsync(query, TestContext.Current.CancellationToken);
        }
        catch (Exception refused) when (refused is not Xunit.Sdk.XunitException)
        {
            refusal = refused;
        }
    }

    private string LockPath() => Path.Combine(repository.FullName, "src", "Generated", "AcmePayments", "kiota-lock.json");

    private ApiClientPlanViewModel Plan() => plan ?? throw new InvalidOperationException("no plan: " + refusal);

    private static CatalogueEntry Entry(string version) =>
        new(new ServedApi(ApiIdentity.Of("acme-payments", version), ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(PassedAt)));

    /// <summary>Kiota as the PATH of the machine holds it.</summary>
    private sealed class InstalledKiota : IInstalledClientGeneratorGateway
    {
        public GeneratorVersion? Version { get; set; }

        public Task<GeneratorVersion?> VersionAsync(CancellationToken cancellationToken) => Task.FromResult(Version);
    }

    /// <summary>
    /// The Foundry instance, answering the contract of an API at a version as its endpoint does, through the use case behind
    /// it; none for a version it no longer serves, as the adapter translates its refusal.
    /// </summary>
    private sealed class CatalogueInstance(Func<ReadClientContractUseCase> read) : IClientContractsGateway
    {
        public Task<OfferedLanguages> OfferedAsync(CancellationToken cancellationToken) => Task.FromResult(OfferedLanguages.All);

        public async Task<ServedClientContract?> ServedAsync(ApiName api, ApiVersion? version, CancellationToken cancellationToken)
        {
            try
            {
                var served = await read().HandleAsync(new ReadClientContractQuery(api) { Version = version }, cancellationToken);
                return new ServedClientContract(served.Api, served.Content, PortalClientContracts.OperationsOf(new ContractOperationsDescriptions(new YamlContractDescriptions()), served.Content));
            }
            catch (ContractVersionNotServedException)
            {
                return null;
            }
        }
    }

    private sealed class KeptCatalogue(InternalCatalogue catalogue) : IKeptCatalogueGateway
    {
        public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult<InternalCatalogue?>(catalogue);
    }

    /// <summary>Microcks, holding the texts of acme-payments 2.3.0 and 2.4.0 only.</summary>
    private sealed class MicrocksTexts : IApiContractTextsGateway
    {
        public ValueTask<ImportedContractText?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken)
        {
            var file = Path.Combine(Contracts, $"{api.Name.Value}-{api.Version.Value}.yaml");
            return ValueTask.FromResult(File.Exists(file) ? new ImportedContractText(Path.GetFileName(file), File.ReadAllText(file)) : null);
        }

        public ValueTask<CatalogueOperationDescription?> OperationsAsync(string content, CancellationToken cancellationToken) =>
            ValueTask.FromResult<CatalogueOperationDescription?>(null);

        public ValueTask<CatalogueOperationDescription?> EventOperationsAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromResult<CatalogueOperationDescription?>(null);
    }
}
