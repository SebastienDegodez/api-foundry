// Bindings of examples-merge.feature: the query the CLI sends after the export (foundry generate --merge-into),
// PlanExamplesMerge, on an in-memory folder of the API, the real APIExamples text adapter and the contracts of the POC
// read by the real OpenAPI reader. Foundry's proposals and the files merge-examples.py of microcks-agentic-toolkit gives
// are in tests/Resources/reference/examples-merge. The exit code and the JSON report are proven by the CLI integration
// tests. Scenario names start with their number (S1_…S6_).
using System.Diagnostics.CodeAnalysis;
using Foundry.Application.PipelineGeneration;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Infrastructure.ApiExamples;
using Foundry.Infrastructure.OpenApi;
using Reqnroll;

namespace Foundry.UnitTest.PipelineGeneration;

[Binding]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ExamplesMergeSteps
{
    private static readonly string Data = Path.Combine(AppContext.BaseDirectory, "PipelineGeneration", "examples-merge");

    private static readonly string CustomerAccounts = Path.Combine(Data, "toolkit-parity", "customer-accounts-person-file");

    private readonly InMemoryApiFolder folder = new();
    private string api = "customer-accounts";
    private string proposal = File.ReadAllText(Path.Combine(CustomerAccounts, "proposal.examples.yaml"));
    private string? personFile;
    private string? expected;
    private string? firstLine;
    private ExamplesMergeViewModel? merge;
    private ExamplesFileNotMergeableException? refusal;

    // S1_Karim fusionne la génération sans écraser le nominal corrigé à la main
    [Given(@"^le fichier « ([^»]+) » contient un « ([^»]+) » corrigé à la main pour « ([^»]+) »$")]
    public void APersonsFile(string path, string example, string operation)
    {
        personFile = File.ReadAllText(Path.Combine(CustomerAccounts, "customer-accounts", "customer-accounts.examples.yaml"));
        Assert.Contains($"  {operation}:\n    {example}:\n", personFile, StringComparison.Ordinal);
        folder.Holds(path, personFile);
    }

    [Given(@"^Foundry propose « ([^»]+) » et « ([^»]+) » pour « ([^»]+) »$")]
    public void FoundryProposes(string first, string second, string operation)
    {
        Assert.Contains($"  {operation}:\n    {first}:\n", proposal, StringComparison.Ordinal);
        Assert.Contains($"\n    {second}:\n", proposal, StringComparison.Ordinal);
    }

    [When(@"^le pipeline de Karim fusionne la génération dans « ([^»]+) »$")]
    public async Task KarimsPipelineMergesInto(string path)
    {
        var contract = await new OpenApiContractReader().ReadAsync(
            new ContractDocument("openapi.yaml", File.ReadAllText(Path.Combine(Data, "apis", api, "openapi.yaml"))), TestContext.Current.CancellationToken);
        var query = new PlanExamplesMergeQuery(contract, new ProposedFile("examples/proposal.examples.yaml", proposal), path);
        try
        {
            merge = await new PlanExamplesMergeUseCase(folder, new YamlApiExamplesText()).HandleAsync(query, TestContext.Current.CancellationToken);
        }
        catch (ExamplesFileNotMergeableException refused)
        {
            refusal = refused;
        }
    }

    [Then(@"^seul « ([^»]+) » est ajouté à « ([^»]+) »$")]
    public void OnlyThisExampleIsAdded(string example, string operation)
    {
        Assert.Equal([example], Operation(operation).New);
        Assert.Contains($"\n    {example}:\n", Merged(), StringComparison.Ordinal);
    }

    [Then(@"^le fichier fusionné garde au caractère près le fichier de la personne, commentaires et première ligne compris$")]
    public void TheMergedFileKeepsThePersonsFile()
    {
        Assert.NotNull(personFile);
        Assert.StartsWith(personFile, Merged(), StringComparison.Ordinal);
    }

    // S2_Un exemple qu'un autre fichier d'exemples de l'API nomme déjà n'est pas ajouté
    [Given(@"^le fichier « ([^»]+) » de la même API a déjà un exemple « ([^»]+) » pour « ([^»]+) »$")]
    public void AnotherFileOfTheApiNames(string path, string example, string operation) =>
        folder.Holds(path, $"""
            apiVersion: mocks.microcks.io/v1alpha1
            kind: APIExamples
            metadata:
              name: Customer accounts
              version: "1.0.0"
            operations:
              "{operation}":
                {example}:
                  request:
                    parameters:
                      siren: "999999999"
                  response:
                    status: "404"

            """);

    [Then(@"^aucun exemple n'est ajouté à « ([^»]+) »$")]
    public void NoExampleIsAdded(string operation) => Assert.Empty(Operation(operation).New);

    [Then(@"^le rapport dit que « ([^»]+) » de « ([^»]+) » est déjà nommé dans « ([^»]+) »$")]
    public void TheReportSaysWhereItIsNamed(string example, string operation, string file) =>
        Assert.Contains(new SkippedExampleViewModel(example, file), Operation(operation).Skipped);

    // S3_Rien de nouveau, le fichier d'exemples n'est pas réécrit
    [Given(@"^le fichier « ([^»]+) » contient déjà « ([^»]+) » et « ([^»]+) » pour « ([^»]+) »$")]
    public void AFileHoldingBoth(string path, string first, string second, string operation)
    {
        var both = File.ReadAllText(Path.Combine(CustomerAccounts, "expected.examples.yaml"));
        Assert.Contains($"  {operation}:\n    {first}:\n", both, StringComparison.Ordinal);
        Assert.Contains($"\n    {second}:\n", both, StringComparison.Ordinal);
        folder.Holds(path, both);
    }

    [Then(@"^la fusion n'a rien de nouveau à écrire$")]
    public void TheMergeHasNothingNew()
    {
        Assert.NotNull(merge);
        Assert.Null(merge.Merged);
        Assert.NotEmpty(merge.Operations);
        Assert.All(merge.Operations, operation => Assert.Empty(operation.New));
    }

    // S4_Le fichier d'exemples absent est créé avec les métadonnées APIExamples du contrat
    [Given(@"^aucun fichier « ([^»]+) »$")]
    public void NoFile(string path) => Assert.False(folder.Has(path));

    [Then(@"^le fichier créé commence par la ligne « ([^»]+) »$")]
    public void TheCreatedFileStartsWith(string line)
    {
        firstLine = line + "\n";
        Assert.StartsWith(firstLine, Merged(), StringComparison.Ordinal);
    }

    [Then(@"^le fichier créé porte, sous cette ligne, les métadonnées APIExamples « ([^»]+) » « ([^»]+) »$")]
    public void TheCreatedFileCarriesTheMetadata(string name, string version) =>
        Assert.StartsWith($"{firstLine}apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\nmetadata:\n  name: {name}\n  version: \"{version}\"\n", Merged(), StringComparison.Ordinal);

    [Then(@"^le fichier créé contient « ([^»]+) » et « ([^»]+) » pour « ([^»]+) »$")]
    public void TheCreatedFileHolds(string first, string second, string operation)
    {
        Assert.Equal([first, second], Operation(operation).New);
        Assert.Contains($"  {operation}:\n    {first}:\n", Merged(), StringComparison.Ordinal);
        Assert.Contains($"\n    {second}:\n", Merged(), StringComparison.Ordinal);
    }

    // S5_Le rapport pour la machine donne par opération les statuts déclarés, les exemples existants et les nouveaux
    [Then(@"^le rapport donne pour « ([^»]+) » les statuts déclarés « ([^»]+) », les exemples existants « ([^»]+) » et les nouveaux « ([^»]+) »$")]
    public void TheReportGives(string operation, string statuses, string existing, string added)
    {
        var line = Operation(operation);
        Assert.Equal(statuses.Split(", "), line.DeclaredStatuses);
        Assert.Equal(existing.Split(", "), line.Existing);
        Assert.Equal(added.Split(", "), line.New);
    }

    // S6_Foundry fusionne la génération des API du POC comme le toolkit
    [Given(@"^le dépôt de contrats du POC dans l'état « ([^»]+) » pour l'API « ([^»]+) »$")]
    public void ThePocRepository(string state, string name)
    {
        api = name;
        var directory = Path.Combine(Data, "toolkit-parity", state);
        proposal = File.ReadAllText(Path.Combine(directory, "proposal.examples.yaml"));
        var result = Path.Combine(directory, "expected.examples.yaml");
        expected = File.Exists(result) ? File.ReadAllText(result) : null;
        var files = Path.Combine(directory, name);
        foreach (var file in Directory.Exists(files) ? Directory.GetFiles(files) : [])
        {
            folder.Holds($"apis/{name}/{Path.GetFileName(file)}", File.ReadAllText(file));
        }
    }

    [Then(@"^le fichier d'exemples est au caractère près celui que donne merge-examples\.py du toolkit, ligne d'en-tête d'un fichier neuf comprise$")]
    public void TheFileIsTheToolkits()
    {
        Assert.NotNull(merge);
        Assert.NotEmpty(merge.Operations);
        Assert.Equal(expected, merge.Merged);
    }

    // S7_Un fichier d'exemples qui nomme une autre API ou une autre version que le contrat est refusé, rien n'y est fusionné
    [Given(@"^le fichier « ([^»]+) » contient un « ([^»]+) » pour « ([^»]+) » mais nomme l'API « ([^»]+) » « ([^»]+) »$")]
    public void AFileOfAnotherApi(string path, string example, string operation, string name, string version)
    {
        var file = File.ReadAllText(Path.Combine(CustomerAccounts, "customer-accounts", "customer-accounts.examples.yaml"));
        Assert.Contains($"  {operation}:\n    {example}:\n", file, StringComparison.Ordinal);
        const string Metadata = "metadata:\n  name: Customer accounts\n  version: \"1.0.0\"\n";
        Assert.Contains(Metadata, file, StringComparison.Ordinal);
        folder.Holds(path, file.Replace(Metadata, $"metadata:\n  name: {name}\n  version: \"{version}\"\n", StringComparison.Ordinal));
    }

    [Then(@"^la fusion est refusée : le fichier d'exemples n'est pas celui de l'API et de la version du contrat$")]
    public void TheMergeIsRefused()
    {
        Assert.Null(merge);
        Assert.NotNull(refusal);
    }

    private string Merged()
    {
        Assert.Null(refusal);
        Assert.NotNull(merge);
        Assert.NotNull(merge.Merged);
        return merge.Merged;
    }

    private OperationMergeViewModel Operation(string operation)
    {
        Assert.NotNull(merge);
        return Assert.Single(merge.Operations, line => line.Operation == operation);
    }

    /// <summary>The folder of the API, in memory: each file by its path, read in path order.</summary>
    private sealed class InMemoryApiFolder : IApiExamplesFolderGateway
    {
        private readonly SortedDictionary<string, string> files = new(StringComparer.Ordinal);

        public void Holds(string path, string content) => files[path] = content;

        public bool Has(string path) => files.ContainsKey(path);

        public Task<IReadOnlyList<FolderFile>> ReadAsync(string file, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<FolderFile>>([.. files.Where(held => Path.GetDirectoryName(held.Key) == Path.GetDirectoryName(file)).Select(held => new FolderFile(held.Key, held.Value))]);
    }
}
