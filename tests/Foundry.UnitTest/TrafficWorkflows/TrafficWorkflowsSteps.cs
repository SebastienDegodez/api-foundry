using Foundry.Application.TeamSpace;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Proposals;
// Bindings of traffic-workflows.feature: the scenarios enter through Test design's TrafficWorkflowsOfDesign and
// Proposal and decision's PreviewTrafficWorkflowsUseCase and DownloadTrafficWorkflowUseCase, wired as the composition root
// wires them. The traffic is the in-memory exchange log CorrelatedTraffic, read through Traffic observation's
// ListObservedExchangesUseCase; Order API 1.3 is the in-memory OrderApiWorkflowContract; Microcks, for the API ownership
// rule, is the in-memory CorrectionSources; the document is written by FlatWorkflowDocuments, one line per scalar; the
// format checks pass (ScriptedDeliveryChecks). Scenario names start with their number (S1_, S2_).
using System.Globalization;
using System.Text.RegularExpressions;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Application.Traffic;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.ContractCorrection;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.ScenarioWorkflows;
using Reqnroll;
using StepView = Foundry.Application.Shared.Design.ScenarioWorkflows.WorkflowStepView;
using Workflows = Foundry.Application.Shared.Design.TrafficWorkflows;

namespace Foundry.UnitTest.TrafficWorkflows;

[Binding]
public sealed partial class TrafficWorkflowsSteps
{
    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");
    private const string ContractFile = "order-api-1.3.yaml";
    private const string ArazzoCheck = "arazzo-1.1";
    private static readonly ContractDocument Contract = new(ContractFile, "openapi: 3.0.3");

    private readonly CorrectionSources sources = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly OrderApiWorkflowContract orderApi = new();
    private readonly CorrelatedTraffic traffic = new();
    private readonly PreviewTrafficWorkflowsUseCase preview;
    private readonly DownloadTrafficWorkflowUseCase download;

    private CorrelationView? correlation;
    private TrafficWorkflowsPreview? previewed;
    private ScenarioWorkflowFile? downloaded;

    public TrafficWorkflowsSteps()
    {
        var composition = new TrafficWorkflowComposition(new TrafficWorkflowsOfDesign(
            new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), contractReader),
            new PreparedWorkflowContracts(orderApi.Contract),
            new FlatWorkflowDocuments(),
            TeamInputs.Of(PaymentsTeam, new ClaireLinks(PaymentsTeam), new Foundry.UnitTest.TeamSpace.InMemoryTeamFolder(), traffic)));
        var checks = new ScriptedDeliveryChecks();
        preview = new PreviewTrafficWorkflowsUseCase(composition, checks);
        download = new DownloadTrafficWorkflowUseCase(composition, checks);
        contractReader.Prepare(
            ContractFile,
            ContractMother.RestContract(ApiIdentity.Of("Order API", "1.3").DisplayName(), [new OperationKey("POST /orders"), new OperationKey("GET /orders/{orderId}")]));
    }

    [Given(@"le contrat Order API 1.3 des parcours de Claire, avec ses opérations, ses exemples nommés et ses links :")]
    public void OrderApi(DataTable operations)
    {
        foreach (var row in operations.Rows)
        {
            orderApi.Operation(
                row["opération"],
                row["operationId"],
                int.Parse(row["succès"], NumberStyles.None, CultureInfo.InvariantCulture),
                [.. row["exemples"].Split(',').Select(part => part.Trim())],
                row["links"]);
        }
    }

    [Given(@"^dans ce contrat, (.+)$")]
    public void Examples(string written)
    {
        var examples = Example().Matches(written);
        orderApi.Body("createOrder", examples[0].Groups[1].Value, "/id", examples[0].Groups[2].Value);
        orderApi.Parameter("payOrder", examples[1].Groups[1].Value, "orderId", examples[1].Groups[2].Value);
        orderApi.Body("payOrder", examples[1].Groups[1].Value, "/id", examples[1].Groups[3].Value);
        orderApi.Parameter("getOrder", examples[2].Groups[1].Value, "orderId", examples[2].Groups[2].Value);
        orderApi.Body("getOrder", examples[2].Groups[1].Value, "/id", examples[2].Groups[2].Value);
        orderApi.Parameter("getPayment", examples[3].Groups[1].Value, "paymentId", examples[3].Groups[2].Value);
        orderApi.Body("getPayment", examples[3].Groups[1].Value, "/id", examples[3].Groups[2].Value);
    }

    [Given(@"^(\d+) sessions observées, chacune corrélée par son en-tête « ([^»]+) », qui appellent dans l'ordre :$")]
    public void HeaderSessions(int count, string header, DataTable operations) =>
        traffic.Sessions(PaymentsTeam, count, header, Column(operations));

    [Given(@"^(\d+) sessions observées, chacune corrélée par son en-tête « ([^»]+) », qui font (\d+) appels, en alternance « ([^»]+) » puis « ([^»]+) »$")]
    public void AlternateCalls(int count, string header, int calls, string first, string second) =>
        traffic.Sessions(PaymentsTeam, count, header, [.. Enumerable.Range(0, calls).Select(index => index % 2 == 0 ? first : second)]);

    [Given(@"^(\d+) sessions observées, chacune corrélée seulement par son trace_id, qui appellent dans l'ordre :$")]
    public void TraceSessions(int count, DataTable operations) => traffic.Sessions(PaymentsTeam, count, string.Empty, Column(operations));

    [When(@"^Claire construit les workflows depuis le trafic corrélé par « ([^»]+) », trace_id en secours$")]
    public async Task Build(string header)
    {
        correlation = new CorrelationView(header, true);
        previewed = await preview.PreviewAsync(new PreviewTrafficWorkflowsQuery(PaymentsTeam, Contract, correlation), TestContext.Current.CancellationToken);
    }

    [When(@"^Claire télécharge le workflow « ([^»]+) » qu'elle a prévisualisé depuis le trafic$")]
    public async Task DownloadPreviewed(string workflowId) =>
        downloaded = await download.DownloadAsync(new DownloadTrafficWorkflowQuery(PaymentsTeam, Contract, correlation!, workflowId, Delivery().Digest), TestContext.Current.CancellationToken);

    [Then(@"^un workflow de (\d+) étapes est proposé depuis le trafic, dans le fichier « ([^»]+) »$")]
    public void Proposed(int steps, string file)
    {
        var workflow = Only().Workflow;
        Assert.True(workflow.Built, "not built: " + workflow);
        Assert.Equal(steps, workflow.Steps.Count);
        Assert.Equal(file, workflow.File);
    }

    [Then(@"^aucun workflow n'est proposé depuis le trafic : son appel n° (\d+), « ([^»]+) », est signalé « ([^»]+) » pour « ([^»]+) »$")]
    public void FlaggedCall(int position, string operation, string flag, string detail)
    {
        var workflow = Only().Workflow;
        Assert.False(workflow.Built, workflow.ToString());
        Assert.Equal(
            new StepView(position, operation, string.Empty, string.Empty, string.Empty, [], [], [], flag, detail),
            Assert.Single(workflow.Steps, step => step.Flag.Length > 0));
    }

    [Then(@"^ses étapes appellent dans l'ordre (.+)$")]
    public void Operations(string written) =>
        Assert.Equal(
            Quoted().Matches(written).Select(found => found.Groups[1].Value).ToList(),
            Only().Workflow.Steps.Select(step => step.Operation).ToList());

    [Then(@"^il est corrélé par « ([^»]+) » sur (\d+) sessions, sans être marqué à revoir$")]
    public void Correlated(string correlatedBy, int sessions) => Journey(correlatedBy, sessions, review: false);

    [Then(@"^il est corrélé par « ([^»]+) » sur (\d+) sessions, marqué à revoir$")]
    public void ToReview(string correlatedBy, int sessions) => Journey(correlatedBy, sessions, review: true);

    [Then(@"la structure du workflow est validée par Foundry")]
    public void StructureValidated()
    {
        var delivery = Delivery();
        Assert.True(delivery.Checks.Deliverable, delivery.ToString());
        Assert.Equal(["passed"], delivery.Checks.Checks.Where(check => check.Check == ArazzoCheck).Select(check => check.Outcome).ToList());
    }

    [Then(@"^la variante « ([^»]+) » est listée sur (\d+) sessions$")]
    public void Variant(string operations, int sessions) =>
        Assert.Equal(
            [new Workflows.VariantView(operations.Split(" → ").ToValueList(), sessions, 0)],
            Only().Journey.Variants);

    [Then(@"^le fichier téléchargé est « ([^»]+) », le document prévisualisé$")]
    public void DownloadedAsPreviewed(string name)
    {
        Assert.Equal(name, downloaded!.Name);
        Assert.Equal(Only().Workflow.Document, downloaded.Content);
        Assert.Equal(Delivery().Digest, ContentDigest.Of(downloaded.Content).Value);
    }

    [Then(@"aucun échange brut n'apparaît dans le document : ni identifiant de corrélation, ni trace_id, ni valeur de chemin, d'en-tête ou de corps observée")]
    public void NoRawExchange()
    {
        Assert.NotEmpty(traffic.Values);
        Assert.True(downloaded!.Content.Length > 0);
        Assert.Equal([], traffic.Values.Where(value => downloaded.Content.Contains(value, StringComparison.Ordinal)).ToList());
    }

    private void Journey(string correlatedBy, int sessions, bool review)
    {
        var journey = Only().Journey;
        Assert.Equal((correlatedBy, sessions, review), (journey.Correlation, journey.Sessions, journey.Review));
    }

    private Workflows.TrafficWorkflowView Only() => Assert.Single(previewed!.Workflows.Workflows);

    private ScenarioWorkflowsPreview.WorkflowDeliveryView Delivery()
    {
        var workflowId = Only().Workflow.WorkflowId;
        return previewed!.Deliveries.FirstOrDefault(delivery => delivery.WorkflowId == workflowId)
            ?? throw new InvalidOperationException("no delivery for " + workflowId + " in " + previewed.Deliveries);
    }

    private static List<string> Column(DataTable table) => [table.Header.First(), .. table.Rows.Select(row => row[0])];

    [GeneratedRegex("« ([^»]+) » (?:crée|paie|relit) ([^ ,]+)(?: et crée ([^ ,]+))?")]
    private static partial Regex Example();

    [GeneratedRegex("« ([^»]+) »")]
    private static partial Regex Quoted();
}
