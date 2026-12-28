// Bindings of local-client-generation.feature: the plan of a typed client from the text of a contract file, without a Foundry
// instance (FR-401, FR-405, FR-410), at the use-case level: PlanApiClientUseCase over the contract Karim holds, read for real, the
// real lock of Kiota in a temporary repository and the version Foundry pins; the Kiota installed is a double. Kiota itself and
// the command line are proven by Foundry.IntegrationTest (Cli/LocalClientGenerateTests).
using System.Diagnostics.CodeAnalysis;
using Foundry.Application.ClientGeneration;
using Foundry.Application.ContractAudits;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.ContractCompatibility;
using Reqnroll;

namespace Foundry.UnitTest.ClientGeneration;

[Binding]
[Scope(Tag = "local-client-generation")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class LocalClientGenerationSteps : IDisposable
{
    private const string Server = "https://payments.acme.internal/v2";

    private readonly DirectoryInfo repository = Directory.CreateTempSubdirectory("checkout-service-");
    private readonly InstalledKiota installed = new();
    private string contract = string.Empty;
    private ApiClientPlanViewModel? plan;
    private Exception? refusal;

    public void Dispose() => repository.Delete(recursive: true);

    [Given(@"^Kiota est installé à la version épinglée par Foundry$")]
    public void KiotaIsInstalled() => installed.Version = Pinned();

    [Given(@"^Kiota n'est pas installé$")]
    public void KiotaIsNotInstalled() => installed.Version = null;

    [Given(@"^Karim a le contrat acme-payments ([0-9.]+) dans un fichier$")]
    public void KarimHasTheContract(string version) =>
        contract = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ClientGeneration", "reference", "acme-payments-" + version + ".yaml"));

    [Given(@"^le titre du contrat est « ([^»]+) »$")]
    public void TheTitleIs(string title) => Replace("title: acme-payments", "title: " + title);

    [Given(@"^le serveur du contrat est « ([^»]*) »$")]
    public void TheServerIs(string server) =>
        Replace("servers:\n  - url: " + Server + "\n", server.Trim().Length == 0 ? string.Empty : "servers:\n  - url: \"" + server.Trim() + "\"\n");

    [Given(@"^le fichier de Karim contient « ([^»]+) »$")]
    public void TheFileHolds(string text) => contract = text;

    [Given(@"^le fichier de Karim commence par une marque d'ordre des octets et contient$")]
    public void TheFileStartsWithAMarkAndHolds(string text) => contract = "\uFEFF" + text;

    [Given(@"^un discriminant du contrat nomme le schéma « ([^»]+) »$")]
    public void ADiscriminatorNames(string schema) =>
        Replace("\n  schemas:\n", "\n  schemas:\n    " + schema + ": {type: object}\n    Instrument:\n      type: object\n      discriminator: {propertyName: kind, mapping: {card: " + schema + "}}\n");

    [Given(@"^un exemple du contrat est gardé à « ([^»]+) »$")]
    public void AnExampleIsKeptAt(string address) => Replace("\ncomponents:\n", "\ncomponents:\n  examples: {refund: {externalValue: \"" + address + "\"}}\n");

    [Given(@"^un schéma du contrat est dans « ([^»]+) »$")]
    public void ASchemaIsElsewhere(string reference) => Replace("\n  schemas:\n", "\n  schemas:\n    Elsewhere:\n      $ref: \"" + reference + "\"\n");

    [Given(@"^le verrou du dépôt tient la version « ([^»]+) » et le filtre « ([^»]+) »$")]
    public void TheLockHolds(string version, string filter) => WriteLock("src/Generated/AcmePayments", "CSharp", "../AcmePayments-" + version, filter, Pinned().Value);

    [Given(@"^le verrou du dépôt a été écrit par Kiota « ([^»]+) »$")]
    public void TheLockWasWrittenBy(string kiota) => WriteLock("src/Generated/AcmePayments", "CSharp", "../AcmePayments-2.3.0", "/payments#GET", kiota);

    [Given(@"^le dossier « ([^»]+) » tient le code Python de l'API « ([^»]+) »$")]
    public void TheFolderHoldsAnotherApi(string folder, string api) => WriteLock(folder, "Python", "../" + api + "-1.0.0", "/payments#GET", Pinned().Value);

    [When(@"^Karim prépare le code en « ([^»]+) » depuis son fichier$")]
    public Task KarimPlans(string language) => PlanAsync(null, language, []);

    [When(@"^Karim prépare le code d'« ([^»]+) » en « ([^»]+) » depuis son fichier$")]
    public Task KarimPlansNamed(string api, string language) => PlanAsync(new ApiName(api), language, []);

    [When(@"^Karim prépare le code en « ([^»]+) » depuis son fichier avec les opérations « ([^»]+) »$")]
    public Task KarimPlansOperations(string language, string operations) => PlanAsync(null, language, [operations]);

    [Then(@"^Kiota reçoit le contrat du fichier, avec ses 14 opérations et son serveur$")]
    public void KiotaReceivesTheContract()
    {
        Assert.Equal(14, Plan().Contract.Split('\n').Count(line => line.TrimStart().StartsWith("operationId: ", StringComparison.Ordinal)));
        Assert.Contains("servers:\n- url: " + Server + "\n", Plan().Contract.ReplaceLineEndings("\n"), StringComparison.Ordinal);
        Assert.Empty(Plan().IncludePaths);
        Assert.Empty(Plan().ExcludePaths);
        Assert.NotEmpty(Plan().Packages);
        Assert.Null(Plan().LockedGeneratorVersion);
    }

    [Then(@"^Kiota lit un contrat sans alias, sans clé de fusion ni accolades$")]
    public void KiotaReadsAPlainContract() => Assert.DoesNotMatch(@"[&*{}]|<<|\uFEFF", Plan().Contract);

    [Then(@"^le code d'« ([^»]+) » « ([^»]+) » est écrit dans « ([^»]+) »$")]
    public void TheCodeIsWrittenIn(string api, string version, string folder)
    {
        Assert.Equal((ApiIdentity.Of(api, version), folder), (Plan().Api, Plan().Folder));
        Assert.EndsWith("-" + version + ".openapi.yaml", Plan().ContractFile, StringComparison.Ordinal);
    }

    [Then(@"^Kiota ne génère que « ([^»]+) »$")]
    public void KiotaGeneratesOnly(string filter) => Assert.Equal([filter], Plan().IncludePaths);

    [Then(@"^Karim est averti que Kiota « ([^»]+) » a écrit le verrou$")]
    public void KarimIsWarned(string kiota) => Assert.Equal(kiota, Plan().LockedGeneratorVersion);

    [Then(@"^le code appelle « ([^»]+) »$")]
    public void TheCodeCalls(string address) => Assert.Equal(address, Plan().Address);

    [Then(@"^l'adresse de l'API reste à donner$")]
    public void TheAddressIsStillToGive() => Assert.Null(Plan().Address);

    [Then(@"^la préparation est refusée : le dossier tient le code d'une autre API$")]
    public void RefusedForAnotherApi() => Assert.IsType<ClientOfAnotherApiException>(refusal);

    [Then(@"^la préparation est refusée : ce n'est pas un contrat OpenAPI 3$")]
    public void RefusedAsNoContract() => Assert.IsType<HeldContractUnreadableException>(refusal);

    [Then(@"^la préparation est refusée : le contrat renvoie à « ([^»]+) »$")]
    public void RefusedForAReference(string reference) => Assert.Equal(reference, Assert.IsType<HeldContractNotSelfContainedException>(refusal).Reference);

    [Then(@"^la préparation est refusée en nommant l'opération « ([^»]+) »$")]
    public void RefusedForAnOperation(string operation) => Assert.Equal([operation], Assert.IsType<OperationsNotInContractException>(refusal).Operations);

    [Then(@"^la préparation est refusée en nommant la version de Kiota épinglée$")]
    public void RefusedWithoutKiota() => Assert.Equal(Pinned(), Assert.IsType<ClientGeneratorMissingException>(refusal).Expected);

    private async Task PlanAsync(ApiName? api, string language, string[] operations)
    {
        try
        {
            var held = new HeldClientContract(new ContractIdentities(new YamlContractShapes()), contract);
            plan = await new PlanApiClientUseCase(new PinnedKiota(), installed, held, new KiotaLockFiles(repository.FullName), new GoModFile(repository.FullName))
                .HandleAsync(new PlanApiClientQuery(api ?? held.Name, language) { Operations = operations, Update = true }, TestContext.Current.CancellationToken);
        }
        catch (Exception refused) when (refused is not Xunit.Sdk.XunitException)
        {
            refusal = refused;
        }
    }

    /// <summary>Changes the contract, whose text must hold what is replaced.</summary>
    private void Replace(string text, string by)
    {
        Assert.Contains(text, contract, StringComparison.Ordinal);
        contract = contract.Replace(text, by, StringComparison.Ordinal);
    }

    private void WriteLock(string folder, string language, string place, string filter, string kiota)
    {
        var client = repository.CreateSubdirectory(folder);
        File.WriteAllText(Path.Combine(client.FullName, "kiota-lock.json"), $$"""
            { "descriptionLocation": "{{place}}.openapi.yaml", "kiotaVersion": "{{kiota}}", "language": "{{language}}", "includePatterns": ["{{filter}}"], "excludePatterns": [] }
            """);
    }

    private static GeneratorVersion Pinned() => new PinnedKiota().Generator().Version;

    private ApiClientPlanViewModel Plan() => plan ?? throw new InvalidOperationException("no plan: " + refusal);

    /// <summary>Kiota as the PATH of Karim's machine holds it: at a version, or none.</summary>
    private sealed class InstalledKiota : IInstalledClientGeneratorGateway
    {
        public GeneratorVersion? Version { get; set; }

        public Task<GeneratorVersion?> VersionAsync(CancellationToken cancellationToken) => Task.FromResult(Version);
    }
}
