using Foundry.Application.TeamSpace;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Proposals;
// Bindings of resource-lifecycle.feature: the generation enters through ProposeContractExamplesUseCase with the catalogue Foundry
// loads at start-up, the workflows through Test design's ScenarioWorkflowsOfDesign and the coverage through
// ReportTransitionCoverageUseCase, wired as the composition root wires them. Order API 2.0 is in-memory, in the shapes the
// contract reader of a generation (OrderLifecycleContract) and the workflow contracts gateway (OrderApiWorkflowContract)
// answer; Claire's declared transitions are ClaireTransitions. The swagger-parser readers, the file-system reader of
// transitions.yaml and the YAML writer are proven by the infrastructure and app tests. Scenario names start with their number
// (S1_, S2_).
using Foundry.UnitTest.ContractCorrection;
using System.Globalization;
using System.Text.RegularExpressions;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.ContractAudits;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.ScenarioWorkflows;
using Foundry.UnitTest.TeamSpace;
using Reqnroll;
using Workflows = Foundry.Application.Proposal.ScenarioWorkflows;

namespace Foundry.UnitTest.ResourceLifecycle;

[Binding]
public sealed partial class ResourceLifecycleSteps
{
    private const string ContractFile = "order-api-2.0.yaml";
    private const string StateTransitions = "state-transitions";
    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");
    private static readonly ProposalId Proposal = new("proposal-53");
    private static readonly ContractDocument Contract = new(ContractFile, "openapi: 3.0.3");
    private static readonly Dictionary<string, Technique> Techniques = new() { ["transitions d'états"] = Technique.StateTransitions };
    private static readonly Dictionary<string, IReadOnlyList<string>> Paths = new() { ["créer, payer, expédier"] = ["createOrder", "payOrder", "shipOrder"] };

    private readonly OrderApiWorkflowContract orderApi = new();
    private readonly OrderLifecycleContract lifecycle = new();
    private readonly ClaireLinks links = new(PaymentsTeam);
    private readonly ClaireTransitions transitions = new(PaymentsTeam);
    private readonly InMemoryProposalRepository proposals = new();
    private readonly CorrectionSources sources = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly PaymentsTraffic traffic = new();
    private readonly InMemoryTeamFolder teamFolder = new();

    private Regex identifierForm = new(string.Empty);
    private ExampleSet? written;
    private Workflows? composed;
    private TransitionCoverage? coverage;

    public ResourceLifecycleSteps() =>
        contractReader.Prepare(ContractFile, ContractMother.RestContract(ApiIdentity.Of("Order API", "2.0").DisplayName(), [new OperationKey("POST /orders")]));

    [Given(@"le contrat Order API 2.0 de l'équipe de Claire, avec ses opérations, leurs exemples nommés et leurs links :")]
    public void OrderApi(DataTable operations)
    {
        foreach (var row in operations.Rows)
        {
            orderApi.Operation(
                row["opération"],
                row["operationId"],
                int.Parse(row["succès"], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture),
                [(row["exemples"]).Trim()],
                row["links"]);
            lifecycle.Operation(row["opération"], row["succès"]);
        }
    }

    [Given(@"^l'équipe de Claire a désactivé l'algorithme « ([^»]+) »$")]
    public void ClaireSwitchedOff(string algorithm) => teamFolder.SwitchOff(PaymentsTeam, algorithm.Trim());

    [Then(@"aucun workflow du cycle de vie n'est construit")]
    public void NoLifecycleWorkflow() => Assert.Equal([], LifecycleWorkflows());

    [Given(@"^les exemples suivent la commande ([^ ]+), chacun à son statut :$")]
    public void ExamplesFollowTheOrder(string order, DataTable statuses)
    {
        foreach (var row in statuses.Rows)
        {
            var identifier = OperationOf(row["exemple"]);
            if (identifier != "createOrder")
            {
                orderApi.Parameter(identifier, row["exemple"], "orderId", order);
            }

            orderApi.Body(identifier, row["exemple"], "/id", order);
            orderApi.Body(identifier, row["exemple"], "/status", row["statut"]);
        }
    }

    [Given(@"^le statut d'une commande est l'un de (.+)$")]
    public void Statuses(string values)
    {
        var statuses = values.TrimEnd(',').Split(',').Select(part => part.Trim()).ToList();
        foreach (var identifier in new[] { "createOrder", "payOrder", "shipOrder", "getOrder" })
        {
            orderApi.Enumerate(identifier, "status", statuses);
        }

        lifecycle.Statuses(statuses);
    }

    [Given(@"^l'identifiant de commande que le chemin demande suit le motif « ([^»]+) »$")]
    public void TheIdentifierFollowsAPattern(string pattern)
    {
        lifecycle.Identifier(Schemas.Patterned(pattern, null));
        identifierForm = new Regex(pattern);
    }

    [Given(@"^l'identifiant de commande que le chemin demande suit le format « uuid »$")]
    public void TheIdentifierIsAUuid()
    {
        lifecycle.Identifier(Schemas.WithExample("string", "uuid", null));
        identifierForm = Uuid();
    }

    [Given(@"^le contrat donne à « ([^»]+) » l'exemple de réponse « ([^»]+) »$")]
    public void TheContractAnswers(string operation, string answer) => lifecycle.Answer(operation, answer);

    [Given(@"^le dictionnaire de l'équipe de Claire déclare les transitions de « ([^»]+) » :$")]
    public void DeclaredTransitions(string field, DataTable declared)
    {
        foreach (var row in declared.Rows)
        {
            transitions.Declare(field, row["de"], row["vers"]);
        }
    }

    [When(@"^Claire génère les exemples d'Order API 2.0 avec la technique « ([^»]+) »$")]
    public async Task ClaireGenerates(string technique)
    {
        Assert.True(Techniques.TryGetValue(technique, out var selected), "technique connue des scénarios : " + technique);
        teamFolder.Configure(PaymentsTeam, "4211");
        await ContractExampleProposals.Of(
            new TeamGenerationSettings(new TeamSpaceSettings(teamFolder, new NoTeamAiChoices())),
            new LifecycleContractReader(lifecycle),
            new RecordingWriter(this),
            AlgorithmCatalog.Of([]),
            new SeededDrawSource())
            .HandleAsync(new GenerateExamplesQuery(Proposal.Value, PaymentsTeam, Contract, [selected!]), TestContext.Current.CancellationToken)
            .SubmittedIn(proposals, TestContext.Current.CancellationToken);
    }

    [Then(@"^(\d+) exemples sont produits pour « ([^»]+) », un par état :$")]
    public void ExamplesPerState(int count, string operation, DataTable states)
    {
        var produced = Produced(operation).Select(Status).ToList();
        Expectations.Equal(count, written!.Stream().Count(), "exemples produits : " + string.Join(", ", produced));
        Assert.Equal([.. states.Rows.Select(row => row[0])], produced);
    }

    [Then(@"^les (\d+) exemples de « ([^»]+) » demandent (\d+) commandes différentes, chacune de cette forme$")]
    public void EachExampleAsksForItsOwnOrder(int count, string operation, int orders)
    {
        var asked = Produced(operation).Select(example => example.Request().Parameters.Value("orderId")!.Text()).ToList();
        Expectations.Equal(count, asked.Count, string.Join(", ", asked));
        Expectations.Equal(orders, asked.Distinct().Count(), "commandes demandées : " + string.Join(", ", asked));
        Assert.All(asked, order => Assert.Matches(identifierForm, order));
    }

    [Then(@"^chaque exemple de « ([^»]+) » répond la commande qu'il demande et garde « ([^»]+) » du contrat$")]
    public void EachExampleAnswersTheOrderItAsksFor(string operation, string kept) =>
        Assert.All(Produced(operation), example =>
        {
            var answer = example.Response().Payload!.Body!.Json;
            Assert.StartsWith("{\"id\":\"" + example.Request().Parameters.Value("orderId")!.Text() + "\"", answer, StringComparison.Ordinal);
            Assert.Contains(kept, answer, StringComparison.Ordinal);
        });

    [Then(@"^chaque exemple produit cite « ([^»]+) »$")]
    public async Task EachExampleCites(string algorithm)
    {
        var review = await new RetrieveProposalUseCase(proposals).HandleAsync(new RetrieveProposalQuery(Proposal, PaymentsTeam), TestContext.Current.CancellationToken);
        Assert.Equal(written!.Stream().Count(), review.Items.Count);
        foreach (var item in review.Items)
        {
            Expectations.Equal(AlgorithmRef(algorithm), item.Algorithm, item.Key.ToString()!);
        }

        foreach (var item in review.Items)
        {
            Expectations.Equal(StateTransitions, item.Technique, item.Key.ToString()!);
        }
    }

    [When(@"Claire construit les workflows d'Order API 2.0")]
    public async Task ClaireBuildsTheWorkflows() =>
        composed = await new ScenarioWorkflowComposition(new ScenarioWorkflowsOfDesign(
            new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), contractReader),
            new PreparedWorkflowContracts(orderApi.Contract),
            new ClaireFeatures(),
            TeamInputs.Of(PaymentsTeam, links, teamFolder, traffic),
            new FlatWorkflowDocuments()))
            .ScenarioAsync(PaymentsTeam, Contract, new ValueList<FeatureDocument>([]), TestContext.Current.CancellationToken);

    [Then(@"^un workflow décrit le chemin « ([^»]+) » :$")]
    public void AWorkflowDescribesThePath(string path, DataTable steps)
    {
        var workflow = LifecycleWorkflow(path);
        Assert.Equal(
            [.. steps.Rows.Select(row => steps.Header.Select(column => row[column]).ToList())],
            workflow.Steps.Select(step => new List<string> { step.StepId, step.Operation, State(step.Criteria) }).ToList());
    }

    [Then(@"ce workflow est construit depuis les transitions d'états")]
    public void BuiltFromStateTransitions() =>
        Assert.Equal([StateTransitions], LifecycleWorkflows().Select(workflow => workflow.BuiltFrom).Distinct().ToList());

    [Then(@"^le seul workflow du cycle de vie décrit le chemin « ([^»]+) »$")]
    public void TheOnlyLifecycleWorkflow(string path)
    {
        Expectations.Equal(1, LifecycleWorkflows().Count, "workflows du cycle de vie : " + string.Join(", ", LifecycleWorkflows()));
        LifecycleWorkflow(path);
    }

    [When(@"Claire consulte la couverture des transitions d'Order API 2.0")]
    public async Task ClaireReadsTheCoverage() =>
        coverage = await new ReportTransitionCoverageUseCase(
            new PreparedWorkflowContracts(orderApi.Contract),
            TeamInputs.Of(PaymentsTeam, links, teamFolder, traffic, transitions: transitions))
            .ReportAsync(new ReportTransitionCoverageQuery(PaymentsTeam, Contract), TestContext.Current.CancellationToken);

    [Then(@"^la couverture des transitions affiche (\d+) sur (\d+)$")]
    public void TheCoverageShows(int covered, int possible) =>
        Expectations.Equal(new List<int> { covered, possible }, new List<int> { coverage!.Covered, coverage.Possible }, coverage.ToString()!);

    [Then(@"^la transition « ([^ ]+) → ([^»]+) » de « ([^»]+) » est nommée non couverte$")]
    public void TheMissingTransitionIsNamed(string from, string to, string field) =>
        Assert.Equal([new TransitionCoverage.MissingTransition(field, from, to)], coverage!.Missing);

    [Then(@"aucune transition n'est nommée non couverte")]
    public void NoMissingTransition() => Assert.Equal([], coverage!.Missing);

    private List<Workflows.ScenarioWorkflowView> LifecycleWorkflows()
    {
        Assert.NotNull(composed);
        return [.. composed.Workflows.Where(workflow => workflow.BuiltFrom == StateTransitions)];
    }

    /// <summary>The built lifecycle workflow whose steps are the operations of the path.</summary>
    private Workflows.ScenarioWorkflowView LifecycleWorkflow(string path)
    {
        Assert.True(Paths.TryGetValue(path, out var operations), "chemin connu des scénarios : " + path);
        return LifecycleWorkflows().Where(workflow => workflow.Built)
            .FirstOrDefault(workflow => workflow.Steps.Select(step => step.StepId).SequenceEqual(operations!))
            ?? throw new Xunit.Sdk.XunitException("aucun workflow construit pour « " + path + " » parmi " + string.Join(", ", composed!.Workflows));
    }

    private static string State(IReadOnlyList<string> criteria) =>
        criteria.Select(criterion => StatusCriterion().Match(criterion)).Where(match => match.Success).Select(match => match.Groups[1].Value).FirstOrDefault() ?? string.Empty;

    private static string OperationOf(string example) => example switch
    {
        "commande-creee" => "createOrder",
        "commande-payee" => "payOrder",
        "commande-expediee" => "shipOrder",
        _ => "getOrder",
    };

    private List<Example> Produced(string operation)
    {
        Assert.NotNull(written);
        return [.. written.Stream().Where(example => example.Operation().Value == operation)];
    }

    private static string Status(Example example)
    {
        var match = StatusMember().Match(example.Response().Payload?.Body?.Json ?? string.Empty);
        return match.Success ? match.Groups[1].Value : string.Empty;
    }

    private static AlgorithmReference AlgorithmRef(string text)
    {
        var separator = text.LastIndexOf(" v", StringComparison.Ordinal);
        return new AlgorithmReference(text[..separator], int.Parse(text[(separator + 2)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture));
    }

    [GeneratedRegex(@"\A\$response\.body#/status == '([^']+)'\z")]
    private static partial Regex StatusCriterion();

    [GeneratedRegex(@"\A[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}\z")]
    private static partial Regex Uuid();

    [GeneratedRegex("\"status\":\"([^\"]+)\"")]
    private static partial Regex StatusMember();

    /// <summary>The contract reader: answers the lifecycle's contract.</summary>
    private sealed class LifecycleContractReader(OrderLifecycleContract contract) : IContractReaderGateway
    {

        public ValueTask<RestContract> ReadAsync(ContractDocument document, CancellationToken cancellationToken) => ValueTask.FromResult(Read(document));
        public RestContract Read(ContractDocument document) => contract.Contract();
    }

    /// <summary>The examples writer: keeps the examples it is given and answers a text.</summary>
    private sealed class RecordingWriter(ResourceLifecycleSteps steps) : IApiExamplesWriterGateway
    {

        public ValueTask<string> WriteAsync(ApiIdentity api, ExampleSet examples, CancellationToken cancellationToken) => ValueTask.FromResult(Write(api, examples));
        public string Write(ApiIdentity api, ExampleSet examples)
        {
            steps.written = examples;
            return "APIExamples of " + api.DisplayName();
        }
    }
}
