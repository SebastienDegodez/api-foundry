// Bindings of pipeline-generation.feature: the use cases a pipeline run chains, in the order of the CLI (foundry generate):
// InspectContract, GenerateExamples, CheckDelivery, ReportOperationCoverage, ExportDelivery. The exit code, the printed
// lines and the real checks are proven by the CLI integration tests, which run the CLI on the reference datasets. Scenario
// names start with their number (S1_…S3_).
using Foundry.Application.TeamSpace;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ApiMetadata;
using Foundry.Infrastructure.Design;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.ContractAudits;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamSpace;
using Reqnroll;

namespace Foundry.UnitTest.PipelineGeneration;

[Binding]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed partial class PipelineGenerationSteps
{
    private const string ExamplesFile = "examples/order-api-1.0.examples.yaml";

    private static readonly TeamSpaceId TeamSpace = new("payments-team");
    private static readonly ProposalId Proposal = new("proposal-pipeline");

    /// <summary>The checks as the scenarios name them, and their codes.</summary>
    private static readonly Dictionary<string, string> Checks = new() { ["APIExamples valides contre v1alpha1"] = DeliveryCheck.ApiExamplesValid.Code() };

    private readonly InMemoryContractReader contractReader = new();
    private readonly InMemoryProposalRepository proposals = new();
    private readonly InMemoryTeamFolder teamFolder = new();
    private readonly ScriptedDeliveryChecks checks = new();
    private readonly IDeliverySources gate;
    private readonly KnownOutlines outlines = new();

    private Func<ApiIdentity, ExampleSet, string> writer = (api, examples) => "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\n";
    private DeliveryVerdict? verdict;
    private OperationCoverageReportViewModel? coverage;
    private DeliveryExportViewModel? export;
    private ContractDocument document = OrderApiContract.Document();
    private ExampleSet? written;
    private IReadOnlyList<UndeclaredErrorViewModel>? undeclared;

    public PipelineGenerationSteps()
    {
        gate = DeliveryGates.Sources(DeliveryGates.KeepFiles, checks);
        teamFolder.Configure(TeamSpace, "4211");
        contractReader.Prepare(OrderApiContract.Document().Name, OrderApiContract.RestContract());
    }

    // S1_Karim obtient la génération et le rapport de couverture par opération sans ouvrir l'IHM
    [Given(@"^le contrat « ([^»]+) » de six opérations dont quatre déclarent une réponse d'erreur, modifié sur la branche principale$")]
    public void AContractChangedOnTheMainBranch(string contract) => Assert.Equal(OrderApiContract.Name, contract);

    [When("le pipeline de Karim lance la génération")]
    public async Task KarimsPipelineRunsTheGeneration()
    {
        var recording = new WriterOf((api, examples) =>
        {
            written = examples;
            return writer(api, examples);
        });
        var reads = PipelineReads(contractReader, recording);
        var read = await new GeneratePipelineExamplesUseCase(reads, new YamlApiMetadataWriter(), new EmptyMetadataFolder(), Contributor.OfTheTeam)
            .GenerateAsync(new GenerateExamplesQuery(Proposal.Value, TeamSpace, document), TestContext.Current.CancellationToken)
            .SubmittedIn(proposals, TestContext.Current.CancellationToken);
        var result = await PipelineRun.ReportAsync(proposals, gate, new FixedArchiveWriter(), outlines, Proposal.Value, TeamSpace, document, read, TestContext.Current.CancellationToken);
        verdict = result.Verdict;
        coverage = result.Coverage;
        export = result.Export;
        undeclared = result.UndeclaredErrors;
    }

    [Then(@"^le rapport de couverture par opération indique « ([^»]+) »$")]
    public void TheCoverageReportReads(string line)
    {
        var counts = CoverageLine().Match(line);
        Assert.True(counts.Success, line);
        Assert.NotNull(coverage);
        Assert.Equal(int.Parse(counts.Groups[2].Value, CultureInfo.InvariantCulture), coverage.OperationCount());
        Assert.Equal(int.Parse(counts.Groups[1].Value, CultureInfo.InvariantCulture), coverage.WithNominal());
        Assert.Equal(int.Parse(counts.Groups[4].Value, CultureInfo.InvariantCulture), coverage.OperationCount());
        Assert.Equal(int.Parse(counts.Groups[3].Value, CultureInfo.InvariantCulture), coverage.WithError());
        Assert.Equal(coverage.OperationCount(), coverage.Operations.Count);
    }

    [Then(@"^le fichier « ([^»]+) » est produit$")]
    public void TheFileIsProduced(string path)
    {
        Assert.NotNull(export);
        // The examples file comes first; the APIMetadata file of the dispatchers may follow it (#626).
        Assert.Equal(path, export.Files.Select(file => file.Path).First());
        Assert.StartsWith(path, Encoding.UTF8.GetString(export.Archive()), StringComparison.Ordinal);
    }

    // S2_Le pipeline de Karim échoue en nommant le contrôle quand un fichier APIExamples produit est invalide
    [Given(@"^une génération de « ([^»]+) » qui produit un fichier APIExamples avec la propriété « ([^»]+) » en trop$")]
    public void AGenerationWritingAnUnknownProperty(string contract, string property)
    {
        Assert.Equal(OrderApiContract.Name, contract);
        var valid = writer;
        writer = (api, examples) => valid(api, examples) + property + ": generated\n";
        // The real schema check (ParsedDeliveryChecks) reads the property in the file: proven by the CLI integration tests
        // on this same defect.
        checks.Finds(DeliveryCheck.ApiExamplesValid, new CheckFinding(FindingReason.UnknownProperty, ExamplesFile, property));
    }

    [Then(@"^le contrôle en échec « ([^»]+) » est nommé$")]
    public void TheFailedCheckIsNamed(string check)
    {
        Assert.NotNull(verdict);
        Assert.False(verdict.Deliverable);
        Assert.Equal([Checks[check]], verdict.Checks.Where(failed => failed.HasFailed()).Select(failed => failed.Check));
    }

    [Then(@"aucun fichier n'est produit")]
    public void NoFileIsProduced()
    {
        Assert.NotNull(verdict);
        Assert.Equal([Checks["APIExamples valides contre v1alpha1"]], verdict.Checks.Where(failed => failed.HasFailed()).Select(failed => failed.Check));
        Assert.Null(export);
    }

    // S3_Le pipeline de Karim réussit sur des artefacts valides malgré une implémentation non conforme
    [Given(@"^le contrat valide « ([^»]+) » et une implémentation que Microcks juge non conforme$")]
    public void AValidContractAndANonConformingImplementation(string contract) =>
        // No use case of the pipeline takes an implementation or a Microcks test result: there is nothing to give them. The
        // CLI integration test runs a real Microcks conformance test that fails, then the CLI.
        Assert.Equal(OrderApiContract.Name, contract);

    [Then(@"la génération est livrable")]
    public void TheGenerationIsDeliverable()
    {
        Assert.NotNull(verdict);
        Assert.True(verdict.Deliverable);
    }

    // S4_Le rapport du pipeline de Karim rappelle l'erreur attendue que le contrat ne déclare pas, sans l'inventer
    [Given(@"^le contrat « ([^»]+) » dont GET \/customers\/by-siren\/\{siren} ne déclare que 200 et 400$")]
    public void AContractWithoutItsExpectedNotFound(string contract)
    {
        Assert.Equal(CustomerAccountsContract.Name, contract);
        document = CustomerAccountsContract.Document();
        contractReader.Prepare(document.Name, CustomerAccountsContract.RestContract());
        outlines.Know(document.Content, AuditedContracts.CustomerAccountsOutline());
    }

    [Then(@"^le rapport liste « (\d{3}) attendue, non déclarée » pour « ([^»]+) »$")]
    public void TheReportListsTheUndeclaredExpectedError(string status, string operation)
    {
        Assert.NotNull(undeclared);
        Assert.Equal([new UndeclaredErrorViewModel(operation, status)], undeclared);
    }

    [Then(@"^la proposition ne contient aucun exemple (\d{3}) pour « ([^»]+) »$")]
    public void TheProposalHoldsNoExampleOf(string status, string operation)
    {
        Assert.NotNull(written);
        var examples = written.Stream().Where(example => example.Operation() == new OperationKey(operation)).ToList();
        Assert.NotEmpty(examples);
        Assert.DoesNotContain(examples, example => example.Response().Status == status);
    }

    /// <summary>No algorithm declared: the standard techniques need none.</summary>
    private sealed class NoAlgorithms : IAlgorithmDeclarationsGateway
    {

        public ValueTask<IReadOnlyList<DeclaredAlgorithm>> DeclaredAsync(CancellationToken cancellationToken) => ValueTask.FromResult(Declared());
        public IReadOnlyList<DeclaredAlgorithm> Declared() => [];
    }

    /// <summary>The APIExamples writer of the scenario: the lambda its Given may replace.</summary>
    private sealed class WriterOf(Func<ApiIdentity, ExampleSet, string> write) : IApiExamplesWriterGateway
    {

        public ValueTask<string> WriteAsync(ApiIdentity api, ExampleSet examples, CancellationToken cancellationToken) => ValueTask.FromResult(write(api, examples));
    }

    /// <summary>The outlines the audit reads of the scenario's contracts; a contract it is not told of has no operation.</summary>
    private sealed class KnownOutlines : IContractOutlines
    {
        private readonly Dictionary<string, ContractOutline> known = [];

        public void Know(string content, ContractOutline outline) => known[content] = outline;

        public ContractOutline Outline(string content) => known.GetValueOrDefault(content) ?? ContractFixtures.Empty("Order API", "1.0");
    }

    [GeneratedRegex(@"(\d+)/(\d+) opérations avec un nominal, (\d+)/(\d+) avec une erreur")]
    private static partial Regex CoverageLine();

    /// <summary>The generation reads of the pipeline: the settings of the team folder, the contract reader, the writer, the seeded draws and the built-in catalogue.</summary>
    private ExampleGenerationReads PipelineReads(Foundry.Application.Design.IContractReaderGateway reader, IApiExamplesWriterGateway writer) =>
        new(new TeamGenerationSettings(new TeamSpaceSettings(teamFolder, new NoTeamAiChoices())), reader, writer, new SeededDrawSource(),
            AlgorithmCatalog.Of(new NoAlgorithms().Declared()));
}
