// Bindings of pipeline-generation.feature, from scripts/migration/steps2reqnroll.py on PipelineGenerationSteps.java: the use
// cases a pipeline run chains, in the order of the CLI (foundry generate): InspectContract, GenerateExamples, CheckDelivery,
// ReportOperationCoverage, ExportDelivery. The exit code, the printed lines and the real checks are proven by the CLI
// integration tests, which run the CLI on the reference datasets. The When that chains them calls CheckDelivery, a use case
// of the proposal half (EP-011-S11, M4): it is bound there, with the proposal store, the delivery gate (DeliveryGates.Gate over
// KeepFiles and the scripted checks) and the writer of the writer field, and the three scenarios wait in PendingScenarios until then.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.DeliveryPreview;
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
    private readonly InMemoryTeamFolder teamFolder = new();
    private readonly ScriptedDeliveryChecks checks = new();

    private Func<ApiIdentity, ExampleSet, string> writer = (api, examples) => "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\n";
    // Set by the When of the proposal half.
    private DeliveryVerdict? Verdict { get; set; }

    private OperationCoverageReportViewModel? Coverage { get; set; }

    private DeliveryExportViewModel? Export { get; set; }

    private DeliveryBlockedException? Refusal { get; set; }

    public PipelineGenerationSteps()
    {
        teamFolder.Configure(TeamSpace, "4211");
        contractReader.Prepare(OrderApiContract.Document().Name, OrderApiContract.RestContract());
    }

    // S1_Karim obtient la génération et le rapport de couverture par opération sans ouvrir l'IHM
    [Given(@"^le contrat « ([^»]+) » de six opérations dont quatre déclarent une réponse d'erreur, modifié sur la branche principale$")]
    public void AContractChangedOnTheMainBranch(string contract) => Assert.Equal(OrderApiContract.Name, contract);

    [Then(@"^le rapport de couverture par opération indique « ([^»]+) »$")]
    public void TheCoverageReportReads(string line)
    {
        var counts = CoverageLine().Match(line);
        Assert.True(counts.Success, line);
        Assert.NotNull(Coverage);
        Assert.Equal(int.Parse(counts.Groups[2].Value, CultureInfo.InvariantCulture), Coverage.OperationCount());
        Assert.Equal(int.Parse(counts.Groups[1].Value, CultureInfo.InvariantCulture), Coverage.WithNominal());
        Assert.Equal(int.Parse(counts.Groups[4].Value, CultureInfo.InvariantCulture), Coverage.OperationCount());
        Assert.Equal(int.Parse(counts.Groups[3].Value, CultureInfo.InvariantCulture), Coverage.WithError());
        Assert.Equal(Coverage.OperationCount(), Coverage.Operations.Count);
    }

    [Then(@"^le fichier « ([^»]+) » est produit$")]
    public void TheFileIsProduced(string path)
    {
        Assert.Null(Refusal);
        Assert.NotNull(Export);
        Assert.Equal([path], Export.Files.Select(file => file.Path));
        Assert.Equal(path, Encoding.UTF8.GetString(Export.Archive()));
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
        Assert.NotNull(Verdict);
        Assert.False(Verdict.Deliverable);
        Assert.Equal([Checks[check]], Verdict.Checks.Where(result => result.Outcome == "failed").Select(result => result.Check));
    }

    [Then(@"aucun fichier n'est produit")]
    public void NoFileIsProduced()
    {
        Assert.NotNull(Refusal);
        Assert.Equal([DeliveryCheck.ApiExamplesValid], Refusal.Failed().Select(result => result.Check));
        Assert.Null(Export);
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
        Assert.NotNull(Verdict);
        Assert.True(Verdict.Deliverable);
    }

    [GeneratedRegex(@"(\d+)/(\d+) opérations avec un nominal, (\d+)/(\d+) avec une erreur")]
    private static partial Regex CoverageLine();
}
