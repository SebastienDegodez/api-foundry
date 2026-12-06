// Bindings of pipeline-generation.feature, from scripts/migration/steps2reqnroll.py on PipelineGenerationSteps.java: the use
// cases a pipeline run chains, in the order of the CLI (foundry generate): InspectContract, GenerateExamples, CheckDelivery,
// ReportOperationCoverage, ExportDelivery. The exit code, the printed lines and the real checks are proven by the CLI
// integration tests, which run the CLI on the reference datasets. Scenario names start with their number (S1_…S3_).
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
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
    private readonly DeliveryGate gate;

    private Func<ApiIdentity, ExampleSet, string> writer = (api, examples) => "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\n";
    private DeliveryVerdict? verdict;
    private OperationCoverageReportViewModel? coverage;
    private DeliveryExportViewModel? export;
    private DeliveryBlockedException? refusal;

    public PipelineGenerationSteps()
    {
        gate = DeliveryGates.Gate(DeliveryGates.KeepFiles, checks);
        teamFolder.Configure(TeamSpace, "4211");
        contractReader.Prepare(OrderApiContract.Document().Name, OrderApiContract.RestContract());
    }

    // S1_Karim obtient la génération et le rapport de couverture par opération sans ouvrir l'IHM
    [Given(@"^le contrat « ([^»]+) » de six opérations dont quatre déclarent une réponse d'erreur, modifié sur la branche principale$")]
    public void AContractChangedOnTheMainBranch(string contract) => Assert.Equal(OrderApiContract.Name, contract);

    [When("le pipeline de Karim lance la génération")]
    public void KarimsPipelineRunsTheGeneration()
    {
        var overview = new InspectContractUseCase(contractReader).Inspect(new InspectContractQuery(OrderApiContract.Document()));
        new GenerateExamplesUseCase(new RetrieveGenerationSettingsUseCase(teamFolder), contractReader, new WriterOf(writer),
                new SubmitProposalUseCase(proposals), AlgorithmCatalog.Of([]), new SeededDrawSource())
            .Generate(new GenerateExamplesCommand(Proposal.Value, TeamSpace, OrderApiContract.Document()));
        verdict = new CheckDeliveryUseCase(proposals, gate).Handle(new CheckDeliveryQuery(Proposal.Value, TeamSpace));
        coverage = new ReportOperationCoverageUseCase(proposals).Handle(new ReportOperationCoverageQuery(Proposal, TeamSpace, overview.Operations));
        try
        {
            export = new ExportDeliveryUseCase(proposals, gate, new FixedArchiveWriter()).Handle(new ExportDeliveryQuery(Proposal, TeamSpace));
        }
        catch (DeliveryBlockedException blocked)
        {
            refusal = blocked;
        }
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
        Assert.Null(refusal);
        Assert.NotNull(export);
        Assert.Equal([path], export.Files.Select(file => file.Path));
        Assert.Equal(path, Encoding.UTF8.GetString(export.Archive()));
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
        Assert.Equal([Checks[check]], verdict.Checks.Where(result => result.Outcome == "failed").Select(result => result.Check));
    }

    [Then(@"aucun fichier n'est produit")]
    public void NoFileIsProduced()
    {
        Assert.NotNull(refusal);
        Assert.Equal([DeliveryCheck.ApiExamplesValid], refusal.Failed().Select(result => result.Check));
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

    /// <summary>The APIExamples writer of the scenario: the lambda its Given may replace.</summary>
    private sealed class WriterOf(Func<ApiIdentity, ExampleSet, string> write) : IApiExamplesWriterGateway
    {
        public string Write(ApiIdentity api, ExampleSet examples) => write(api, examples);
    }

    [GeneratedRegex(@"(\d+)/(\d+) opérations avec un nominal, (\d+)/(\d+) avec une erreur")]
    private static partial Regex CoverageLine();
}
