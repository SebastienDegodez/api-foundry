// Bindings of problem-details-errors.feature (issue #625): the use cases of `foundry generate`
// (GeneratePipelineExamplesUseCase, then the sequence of PipelineRun) and of `foundry audit` (AuditContractUseCase) on the
// reference contract Customer Errors 1.0 (tests/Resources/cli/reference/customer-errors-1.0), read, written and checked by
// the real adapters, none of which does I/O; the team folder is in memory. Scenario names start with their number (S1_…S5_).
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Nodes;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ApiExamples;
using Foundry.Infrastructure.ApiMetadata;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Draws;
using Foundry.Infrastructure.OpenApi;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.DesignAdapters;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamSpace;
using Reqnroll;

namespace Foundry.UnitTest.PipelineGeneration;

[Binding]
[Scope(Tag = "problem-details-errors")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ProblemDetailsErrorsSteps
{
    private const string None = "aucun";

    private static readonly TeamSpaceId TeamSpace = new("claims-team");

    private readonly InMemoryTeamFolder teamFolder = new();

    private string contractName = string.Empty;
    private PipelineRunReport? run;
    private PipelineExamples? generated;
    private ContractAudit? audit;

    public ProblemDetailsErrorsSteps() => teamFolder.Configure(TeamSpace, "4211");

    private PipelineRunReport Run => run ?? throw new InvalidOperationException("no generation ran");

    [Given(@"^le contrat « ([^»]+) » et un espace d'équipe sans dictionnaire ni règles d'audit$")]
    public void TheContractAndATeamSpaceWithoutDictionaryNorRules(string contract) => contractName = contract;

    [When("Karim génère la proposition du contrat")]
    public async Task KarimGeneratesTheProposal() => run = await Generate();

    [When("Karim audite le contrat")]
    public void KarimAuditsTheContract() =>
        audit = new AuditContractUseCase(new YamlContractOutlines(), TeamAuditChoices.None().RulesetOf(TeamSpace))
            .Audit(new ContractOrigin(SourceKind.File, "contracts/" + contractName + ".yaml"), ContractText());

    // S1_Karim obtient un corps Problem Details pour une erreur déclarée sans schéma
    [Then(@"^« ([^»]+) » de « ([^»]+) » répond le corps Problem Details (\{.*\})$")]
    public void TheErrorAnswersTheProblemDetails(string example, string operation, string body) =>
        Assert.Equal(YamlJson.Canonical(JsonNode.Parse(body)), YamlJson.Canonical(Example(operation, example)["response"]!["body"]));

    // S2_Karim obtient le Problem Details dans le seul type de média déclaré, en application/problem+json sinon
    [Then(@"^« ([^»]+) » de « ([^»]+) » répond en « ([^»]+) »$")]
    public void TheErrorAnswersIn(string example, string operation, string mediaType) =>
        Assert.Equal(mediaType, (string?)Example(operation, example)["response"]!["mediaType"]);

    [Then(@"^« ([^»]+) » de « ([^»]+) » demande « ([^»]+) » par l'en-tête Accept$")]
    public void TheErrorAsksBy(string example, string operation, string accept) =>
        Assert.Equal(accept == None ? null : accept, (string?)Example(operation, example)["request"]!["headers"]?["Accept"]);

    // S3_Karim garde le schéma d'erreur que le contrat déclare
    [Then(@"^« ([^»]+) » de « ([^»]+) » répond en « ([^»]+) » le corps (\{.*\})$")]
    public void TheErrorAnswersInWithTheBody(string example, string operation, string mediaType, string body)
    {
        var response = Example(operation, example)["response"]!;
        Assert.Equal(
            (mediaType, YamlJson.Canonical(JsonNode.Parse(body))),
            ((string?)response["mediaType"], YamlJson.Canonical(response["body"])));
    }

    // S4_Karim voit chaque membre du Problem Details signalé comme valeur déduite à relire
    [Then(@"^le rapport signale « ([^»]+) » comme valeurs déduites à relire dans « ([^»]+) » de « ([^»]+) »$")]
    public void TheReportFlagsTheDeducedValues(string members, string example, string operation) =>
        Assert.Equal(
            members.Split(", "),
            Run.Notes.Notes
                .Where(note => note.Item.Operation.Value == operation && note.Item.ItemName.Value == example && note.Reason == "DeducedValueToReview")
                .Select(note => note.Path[(note.Path.LastIndexOf('.') + 1)..]));

    // S6_Karim retrouve dans le mock chaque erreur au corps Problem Details par sa propre requête (#625 avec #626)
    [Then(@"^le mock déduit sert « ([^»]+) » de « ([^»]+) » à sa propre requête$")]
    public void TheDeducedMockServesTheExampleToItsOwnRequest(string example, string operation)
    {
        var dispatchers = generated!.Dispatchers;
        Assert.Contains(dispatchers.Written, written => written.Operation == operation && written.Rule.Any(line => line.Contains(example, StringComparison.Ordinal)));
        Assert.DoesNotContain(dispatchers.Unreachable, unreached => unreached.Operation == operation && unreached.Example == example);
    }

    [Then(@"^l'instance du Problem Details de « ([^»]+) » de « ([^»]+) » est le chemin de sa requête$")]
    public void TheInstanceIsThePathOfItsRequest(string example, string operation)
    {
        var parameters = Example(operation, example)["request"]!["parameters"]!.AsObject();
        var path = parameters.Aggregate(operation[(operation.IndexOf(' ', StringComparison.Ordinal) + 1)..],
            (template, parameter) => template.Replace("{" + parameter.Key + "}", (string?)parameter.Value, StringComparison.Ordinal));
        Assert.Equal(path, (string?)Example(operation, example)["response"]!["body"]!["instance"]);
    }

    // S5_Karim audite le contrat avec le jeu de règles inchangé
    [Then(@"^l'audit cite le jeu de règles « ([^»]+) »$")]
    public void TheAuditCitesTheRuleset(string ruleset) => Assert.Equal(ruleset, audit!.Report.Ruleset.Text());

    [Then(@"^le jeu « ([^»]+) » garde les règles « ([^»]+) »$")]
    public void TheRulesetKeepsTheRules(string ruleset, string rules)
    {
        var foundry = TeamAuditChoices.None().RulesetOf(TeamSpace);
        Assert.Equal(ruleset, foundry.Identity.Text());
        Assert.Equal(rules.Split(", "), foundry.Rules.Values.Select(rule => rule.Rule.Descriptor.Identity.Text()));
    }

    private async Task<PipelineRunReport> Generate()
    {
        var proposals = new InMemoryProposalRepository();
        var reads = new ExampleGenerationReads(new TeamGenerationSettings(new TeamSpaceSettings(teamFolder, new NoTeamAiChoices())),
            new OpenApiContractReader(), new YamlApiExamplesWriter(), new DigestDrawSource(), AlgorithmCatalog.Of([]));
        generated = await new GeneratePipelineExamplesUseCase(reads, new YamlApiMetadataWriter(), new EmptyMetadataFolder())
            .GenerateAsync(new GenerateExamplesQuery("proposal", TeamSpace, Contract()), TestContext.Current.CancellationToken);
        var read = await new ValueTask<PipelineExamples>(generated).SubmittedIn(proposals, TestContext.Current.CancellationToken);
        return await PipelineRun.ReportAsync(
            proposals, DeliveryGates.Sources(DeliveryGates.KeepFiles, new Foundry.Infrastructure.Checks.ParsedDeliveryChecks()),
            new FixedArchiveWriter(), new YamlContractOutlines(), "proposal", TeamSpace, Contract(), read, TestContext.Current.CancellationToken);
    }

    private ContractDocument Contract() => new("openapi.yaml", ContractText());

    private string ContractText() =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "PipelineGeneration", "reference", contractName, "openapi.yaml"));

    private JsonNode Example(string operation, string name) =>
        YamlJson.Read(Assert.Single(Run.Export!.Files, file => file.Path.EndsWith(".examples.yaml", StringComparison.Ordinal)).Content)!["operations"]![operation]![name]!;
}
