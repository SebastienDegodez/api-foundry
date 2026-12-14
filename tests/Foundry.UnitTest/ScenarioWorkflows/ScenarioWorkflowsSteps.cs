using Foundry.Application.TeamSpace;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Proposals;
// Bindings of scenario-workflows.feature and workflow-links.feature: the scenarios enter through Test design's
// ScenarioWorkflowsOfDesign and Proposal and decision's PreviewScenarioWorkflowsUseCase and
// DownloadScenarioWorkflowUseCase, wired as the composition root wires them. Claire's feature files, her team's mappings and
// Order API 1.3 are in-memory doubles (ClaireFeatures, ClaireMappings, OrderApiWorkflowContract); Microcks, for the API
// ownership rule, is the in-memory InMemorySources; the document is written by FlatWorkflowDocuments, one line per scalar; the
// format checks pass (ScriptedDeliveryChecks). The swagger-parser reader, the YAML writer and the Arazzo schema check are
// proven by the infrastructure tests and the walking skeleton. Scenario names start with their number (S1_, S2_).
using Foundry.UnitTest.ContractCorrection;
using Foundry.UnitTest.DeliveryPreview;
using System.Globalization;
using System.Text.RegularExpressions;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.ContractAudits;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamSpace;
using Reqnroll;
using Workflows = Foundry.Application.Shared.Design.ScenarioWorkflows;

namespace Foundry.UnitTest.ScenarioWorkflows;

[Binding]
public sealed class ScenarioWorkflowsSteps
{
    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");
    private static readonly TeamSpaceId OrdersTeam = new("orders-team");
    private static readonly ApiIdentity OrderApiIdentity = ApiIdentity.Of("Order API", "1.3");
    private const string ContractFile = "order-api-1.3.yaml";
    private const string ArazzoCheck = "arazzo-1.1";
    private static readonly ContractDocument Contract = new(ContractFile, "openapi: 3.0.3");

    private readonly CorrectionSources sources = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly ClaireFeatures features = new();
    private readonly ClaireMappings mappings = new(PaymentsTeam);
    private readonly OrderApiWorkflowContract orderApi = new();
    private readonly ClaireLinks links = new(PaymentsTeam);
    private readonly PaymentsTraffic traffic = new();
    private readonly ScenarioWorkflowComposition composition;
    private readonly ScriptedDeliveryChecks checks = new();
    private readonly PreviewScenarioWorkflowsUseCase preview;
    private readonly DownloadScenarioWorkflowUseCase download;
    private readonly DownloadContractLinksUseCase contractDownload;

    private ScenarioWorkflowsPreview? previewed;
    private ScenarioWorkflowFile? downloaded;
    private ContractLinksFile? downloadedContract;
    private Exception? refusal;

    public ScenarioWorkflowsSteps()
    {
        composition = new ScenarioWorkflowComposition(new ScenarioWorkflowsOfDesign(
            new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), contractReader),
            new PreparedWorkflowContracts(orderApi.Contract),
            features,
            TeamInputs.Of(PaymentsTeam, links, new InMemoryTeamFolder(), traffic, mappings),
            new FlatWorkflowDocuments()));
        preview = new PreviewScenarioWorkflowsUseCase(composition, checks, new GovernedContractLinks(new ContractLinkAnswers(sources)));
        download = new DownloadScenarioWorkflowUseCase(composition, checks);
        contractDownload = new DownloadContractLinksUseCase(composition, new GovernedContractLinks(new ContractLinkAnswers(sources)));
        contractReader.Prepare(
            ContractFile,
            ContractMother.RestContract(OrderApiIdentity.DisplayName(), [new OperationKey("POST /orders"), new OperationKey("GET /orders/{orderId}")]));
    }

    [Given(@"le contrat Order API 1.3 de l'équipe de Claire, avec ses opérations, ses exemples nommés et ses links :")]
    public void OrderApi(DataTable operations)
    {
        foreach (var row in operations.Rows)
        {
            orderApi.Operation(
                row["opération"],
                row["operationId"],
                int.Parse(row["succès"], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture),
                [.. row["exemples"].TrimEnd(',').Split(',').Select(part => part.Trim())],
                row["links"]);
        }
    }

    [Given(@"^la création « ([^»]+) » renvoie l'id ([^ ]+) au statut ([^ ]+)$")]
    public void Creation(string example, string id, string status)
    {
        orderApi.Body("createOrder", example, "/id", id);
        orderApi.Body("createOrder", example, "/status", status);
    }

    [Given(@"^le paiement « ([^»]+) » paie la commande ([^ ]+) et renvoie l'id ([^ ]+)$")]
    public void Payment(string example, string order, string id)
    {
        orderApi.Parameter("payOrder", example, "orderId", order);
        orderApi.Body("payOrder", example, "/id", id);
    }

    [Given(@"^la relecture « ([^»]+) » relit ([^ ]+) au statut ([^ ,]+), « ([^»]+) » relit ([^ ]+) au statut ([^ ,]+), « ([^»]+) » relit ([^ ]+) au statut ([^ ,]+)$")]
    public void Readings(string first, string firstId, string firstStatus, string second, string secondId, string secondStatus, string third, string thirdId, string thirdStatus)
    {
        Reading(first, firstId, firstStatus);
        Reading(second, secondId, secondStatus);
        Reading(third, thirdId, thirdStatus);
    }

    [Given(@"^la relecture « ([^»]+) » relit ([^ ]+)$")]
    public void PaymentReading(string example, string id)
    {
        orderApi.Parameter("getPayment", example, "paymentId", id);
        orderApi.Body("getPayment", example, "/id", id);
    }

    [Given(@"^le statut d'une commande relue est l'un de (.+)$")]
    public void Statuses(string values) =>
        orderApi.Enumerate("getOrder", "status", [.. values.TrimEnd(',').Split(',').Select(part => part.Trim())]);

    [Given(@"^\.foundry/mappings\.yaml de l'équipe de Claire relie les motifs de pas :$")]
    public void Patterns(DataTable patterns)
    {
        foreach (var row in patterns.Rows)
        {
            mappings.Pattern(row["motif"], row["opération"]);
        }
    }

    [Given(@"^le fichier « ([^»]+) » avec le scénario « ([^»]+) » et ses pas :$")]
    public void Scenario(string path, string name, DataTable steps) => features.Scenario(path, name, Column(steps));

    [Given(@"^le fichier « ([^»]+) » dont le contexte \(Background\) a les pas :$")]
    public void Background(string path, DataTable steps) => features.Background(path, Column(steps));

    [Given(@"^le fichier « ([^»]+) » avec le scénario « ([^»]+) » dont le pas fait (\d+) caractères$")]
    public void LongStep(string path, string name, int length)
    {
        const string start = "Claire crée une commande ";
        features.Scenario(path, name, [start + new string('x', length - start.Length)]);
    }

    [Given(@"^\.foundry\/mappings\.yaml ajoute un motif de (\d+) paramètres$")]
    public void PatternWithParameters(int count) =>
        mappings.Pattern(string.Join(' ', Enumerable.Range(0, count).Select(index => "{p" + index.ToString(CultureInfo.InvariantCulture) + "}")), "POST /orders");

    [Given(@"^le fichier « ([^»]+) » avec le scénario « ([^»]+) » de (\d+) pas « ([^»]+) »$")]
    public void RepeatedSteps(string path, string name, int count, string step) => features.Scenario(path, name, [.. Enumerable.Repeat(step, count)]);

    [Given(@"^le fichier « ([^»]+) » que le lecteur Gherkin ne sait pas lire$")]
    public void UnreadableFeature(string path) => features.Unreadable(path);

    [Given(@"^\.foundry/mappings\.yaml ajoute le motif « ([^»]+) » vers « ([^»]+) »$")]
    public void AddedPattern(string pattern, string operation) => mappings.Pattern(pattern, operation);

    [Given(@"Order API 1.3 importée dans Microcks depuis le dépôt de l'équipe des commandes")]
    public void OrderApiOfTheOrdersTeam()
    {
        sources.ImportApi(
            OrderApiIdentity,
            ContractFile,
            Contract.Content,
            new ContractOutline(OrderApiIdentity, new OutlineBody(new OperationOutlines([]), new ContractTerms(new ContractReferences([], []), new PropertyNames([])))));
        sources.ImportFrom(OrderApiIdentity, new RepositoryName(Forge.GitHub, "orders/order-api"));
        sources.Bind(OrdersTeam, new RepositoryScope(Forge.GitHub, "orders/*"));
    }

    [When(@"Claire construit les workflows")]
    [When(@"Claire prévisualise les workflows")]
    public async Task Build()
    {
        refusal = null;
        try
        {
            previewed = await preview.PreviewAsync(new PreviewScenarioWorkflowsQuery(PaymentsTeam, Contract, features.Documents().ToValueList()), TestContext.Current.CancellationToken);
        }
        catch (Exception refused) when (refused is not Xunit.Sdk.XunitException)
        {
            refusal = refused;
        }
    }

    /// <summary>A check of E1.10 finds this from now on: for the refusals no scenario reads (DownloadScenarioWorkflowTests).</summary>
    internal void TheChecksFind(DeliveryCheck check, CheckFinding finding) => checks.Finds(check, finding);

    /// <summary>What refused the last preview or download, if anything did.</summary>
    internal Exception? Refusal => refusal;

    [When(@"^Claire télécharge le workflow de « ([^»]+) » sans l'avoir prévisualisé$")]
    public async Task DownloadUnpreviewed(string name) => await Fetch(await ComposedId(name), () => new string('0', 64));

    [When(@"^Claire télécharge le workflow de « ([^»]+) » qu'elle a prévisualisé$")]
    public async Task DownloadPreviewed(string name) => await Fetch(Workflow(name).WorkflowId, () => Delivery(name).Digest);

    [When(@"^Claire télécharge le workflow « ([^»]+) » qu'elle a prévisualisé$")]
    public async Task DownloadPreviewedById(string workflowId) =>
        await Fetch(workflowId, () => previewed!.Deliveries.First(delivery => delivery.WorkflowId == workflowId).Digest);

    [Then(@"^un document Arazzo 1\.1 de (\d+) étapes est proposé pour « ([^»]+) », dans le fichier « ([^»]+) »$")]
    public void Proposed(int steps, string name, string file)
    {
        var workflow = Workflow(name);
        Assert.True(workflow.Built, workflow.ToString());
        Assert.Equal(file, workflow.File);
        Assert.True(workflow.Document.StartsWith("arazzo: 1.1.0\n", StringComparison.Ordinal), workflow.Document);
        Expectations.Equal(steps, Lines(workflow, " > stepId: ").Count, workflow.Document);
        Assert.Equal(steps, workflow.Steps.Count);
    }

    [Then(@"sa structure est validée par Foundry")]
    public void StructureValidated()
    {
        var delivery = Delivery("Payer une commande");
        Assert.True(delivery.Checks.Deliverable, delivery.ToString());
        Assert.Equal(["passed"], delivery.Checks.Checks.Where(check => check.Check == ArazzoCheck).Select(check => check.Outcome).ToList());
    }

    [Then(@"^les étapes de « ([^»]+) » sont :$")]
    public void Steps(string name, DataTable expected) =>
        Assert.Equal(
            [.. expected.Rows.Select(row => new List<string> { row["étape"], row["opération"], row["exemple"] })],
            Workflow(name).Steps.Select(step => new List<string> { step.StepId, step.Operation, step.Example }).ToList());

    [Then(@"chaque étape du document référence son opération et son exemple")]
    public void DocumentReferences()
    {
        var workflow = Workflow("Payer une commande");
        Assert.Equal([.. workflow.Steps.Select(step => Identifier(step)!)], Lines(workflow, " > operationId: "));
        Assert.Equal(workflow.Steps.Select(step => step.Example).ToList(), Lines(workflow, " > x-foundry-example: "));
    }

    [Then(@"^l'étape « ([^»]+) » produit « ([^»]+) » depuis « ([^»]+) »$")]
    public void Produces(string stepId, string output, string expression) =>
        Assert.Equal([new Workflows.StepOutputView(output, expression, "contract")], Step(stepId).Outputs);

    [Then(@"^l'étape « ([^»]+) » consomme « ([^»]+) » produit par « ([^»]+) »$")]
    public void Consumes(string stepId, string parameter, string producer)
    {
        Assert.Equal([new Workflows.StepInputView(parameter, "path", producer, parameter, "contract")], Step(stepId).Inputs);
        Assert.Contains("value: $steps." + producer + ".outputs." + parameter + "\n", Workflow("Payer une commande").Document, StringComparison.Ordinal);
    }

    [Then(@"^l'exemple de « ([^»]+) » relit l'id ([^ ]+) que l'exemple de « ([^»]+) » a créé$")]
    public void CoherentExample(string reader, string id, string creator)
    {
        var readings = new Dictionary<string, string>
        {
            ["commande-en-attente"] = "ORD-104233",
            ["autre-commande"] = "ORD-999999",
            ["commande-payee"] = "ORD-104233",
        };
        Assert.Equal("commande-creee", Step(creator).Example);
        Assert.Equal(id, readings.GetValueOrDefault(Step(reader).Example));
    }

    [Then(@"^le critère de succès de « ([^»]+) » est « ([^»]+) »$")]
    public void Criterion(string stepId, string criterion) =>
        Assert.Equal(["$statusCode == 200", criterion], Step(stepId).Criteria);

    [Then(@"^aucun workflow n'est proposé pour « ([^»]+) »$")]
    public void NotProposed(string name)
    {
        var workflow = Workflow(name);
        Assert.False(workflow.Built, workflow.ToString());
        Assert.Equal(string.Empty, workflow.Document);
        Assert.Equal(string.Empty, workflow.File);
        Assert.True(previewed!.Deliveries.All(delivery => delivery.WorkflowId != workflow.WorkflowId));
    }

    [Then(@"^l'étape « ([^»]+) » est signalée « ([^»]+) » pour « ([^»]+) »$")]
    public void Flagged(string text, string flag, string detail)
    {
        var step = StepWithText(text);
        Assert.Equal([flag, detail], [step.Flag, step.Detail]);
    }

    [Then(@"^les étapes « ([^»]+) » et « ([^»]+) » ne sont pas signalées$")]
    public void NotFlagged(string first, string second) =>
        Assert.Equal([string.Empty, string.Empty], [StepWithText(first).Flag, StepWithText(second).Flag]);

    [Then(@"^son pas est signalé « ([^»]+) »$")]
    public void LongStepFlagged(string flag) =>
        Assert.Equal([flag], Workflow("Un pas trop long").Steps.Select(step => step.Flag).ToList());

    [Then(@"^(\d+) motif est compté non lu$")]
    public void UnreadPatterns(int count) =>
        Assert.True(Flows().Unread.Contains(new Workflows.UnreadView("pattern", count)), Flows().Unread.ToString());

    [Then(@"^le pas n° (\d+) de « ([^»]+) », « ([^»]+) », est signalé « ([^»]+) » pour « ([^»]+) », sans opération ni exemple$")]
    public void FlaggedAt(int position, string name, string text, string flag, string detail) =>
        Assert.Equal(
            new Workflows.WorkflowStepView(position, text, string.Empty, string.Empty, string.Empty, [], [], [], flag, detail),
            Assert.Single(Workflow(name).Steps, step => step.Flag.Length > 0));

    [Then(@"^seule (\d+) valeur capturée est comptée non lue$")]
    public void OnlyUnreadCaptures(int count) => Assert.Equal([new Workflows.UnreadView("capture", count)], Flows().Unread);

    [Then(@"^seul (\d+) fichier est compté non lu$")]
    public void OnlyUnreadFeatures(int count) => Assert.Equal([new Workflows.UnreadView("feature", count)], Flows().Unread);

    [Then(@"^rien n'est compté non lu$")]
    public void NothingUnread() => Assert.Empty(Flows().Unread);

    [Then(@"^le téléchargement est refusé : le workflow de « ([^»]+) » n'est plus celui prévisualisé$")]
    public async Task Outdated(string name)
    {
        var outdated = Assert.IsType<ScenarioWorkflowOutdatedException>(refusal);
        Assert.Equal(await ComposedId(name), outdated.WorkflowId);
    }

    [Then(@"^le fichier Arazzo téléchargé est « ([^»]+) » et son contenu est le document prévisualisé$")]
    public void DownloadedAsPreviewed(string name)
    {
        Assert.Equal(name, downloaded!.Name);
        Assert.Equal(Workflow("Payer une commande").Document, downloaded.Content);
    }

    [Then(@"^le fichier Arazzo téléchargé est « ([^»]+) » et son contenu est le document prévisualisé du workflow « ([^»]+) », de (\d+) étapes$")]
    public void DownloadedAsPreviewedById(string name, string workflowId, int steps)
    {
        var workflow = Flows().Workflows.First(view => view.WorkflowId == workflowId);
        Assert.Equal(name, downloaded!.Name);
        Assert.Equal(workflow.Document, downloaded.Content);
        Assert.Equal(steps, workflow.Steps.Count);
    }

    [Then(@"^(\d+) workflows sont proposés pour le scénario « ([^»]+) » : « ([^»]+) » et « ([^»]+) »$")]
    public void SameReference(int count, string name, string first, string second)
    {
        Assert.Equal([first, second], Flows().Workflows.Where(workflow => workflow.Name == name).Select(workflow => workflow.WorkflowId).ToList());
        Assert.Equal([first, second], previewed!.Deliveries.Select(delivery => delivery.WorkflowId).ToList());
        Assert.Equal(count, previewed.Deliveries.Select(delivery => delivery.Scenario).Count(scenario => scenario == Reference(name)));
    }

    [Then(@"la construction est refusée : Order API 1.3 appartient à l'équipe des commandes")]
    public void OwnedByAnotherTeam()
    {
        var refused = Assert.IsType<ApiOwnedByAnotherTeamException>(refusal);
        Assert.Equal(OrderApiIdentity, refused.Api);
        Assert.Equal([OrdersTeam], refused.Owner.Teams);
    }

    [Given(@"^le paiement « ([^»]+) » paie la commande ([^ ]+) et renvoie le paymentId ([^ ]+)$")]
    public void PaymentWithItsPaymentId(string example, string order, string paymentId)
    {
        orderApi.Parameter("payOrder", example, "orderId", order);
        orderApi.Body("payOrder", example, "/paymentId", paymentId);
    }

    [Given(@"^la relecture « ([^»]+) » relit la commande ([^ ]+) au statut ([^ ]+)$")]
    public void OrderReading(string example, string id, string status) => Reading(example, id, status);

    [Given(@"^l'en-tête « Location: ([^»]+) » observé sur (\d+) créations? « ([^»]+) » qui renvoie(?:nt)? l'id ([^ ]+)$")]
    public void ObservedLocations(string location, int creations, string operation, string id) =>
        traffic.Creations(PaymentsTeam, operation, creations, location, "{\"id\":\"" + id + "\",\"status\":\"CREATED\"}");

    [Given(@"^\.foundry/dictionaries/links\.yaml de l'équipe de Claire déclare les liens :$")]
    public void DeclaredLinks(DataTable declared)
    {
        foreach (var row in declared.Rows)
        {
            links.Link(row["opération"], row["cible"], row["paramètre"], row["expression"]);
        }
    }

    [Given(@"^le contrat Order API 1\.3 reçoit l'entrée links en (\d+) lignes$")]
    public void PatchedContract(int lines) =>
        sources.Revise(
            Contract.Content,
            Contract.Content + "\n" + string.Join("\n", Enumerable.Range(0, lines).Select(line => "# links entry, line " + (line + 1).ToString(CultureInfo.InvariantCulture))));

    [When(@"^Claire valide le workflow de « ([^»]+) »$")]
    public async Task Validate(string name)
    {
        await Build();
        Assert.True(Workflow(name).Built, Workflow(name).ToString());
    }

    [When(@"Claire télécharge le contrat avec ses links sans l'avoir prévisualisé")]
    public async Task DownloadContractUnpreviewed() => await FetchContract(new string('0', 64));

    [When(@"Claire télécharge le contrat avec ses links qu'elle a prévisualisé")]
    public async Task DownloadContractPreviewed() => await FetchContract(previewed!.Links.Digest);

    [Then(@"^le lien de « ([^»]+) » vers la relecture « ([^»]+) » est déduit de l'en-tête Location observé sur (\d+) créations$")]
    public void Deduced(string operation, string target, int calls) =>
        Assert.Equal(
            [new List<string> { operation, target, calls.ToString(CultureInfo.InvariantCulture) }],
            Flows().DeducedLinks.Select(link => new List<string> { link.Operation, link.Target, link.Calls.ToString(CultureInfo.InvariantCulture) }).ToList());

    [Then(@"^dans « ([^»]+) », l'étape « ([^»]+) » consomme « ([^»]+) » que « ([^»]+) » produit depuis « ([^»]+) », par le lien « ([^»]+) »$")]
    public void ChainedBy(string name, string consumer, string parameter, string producer, string expression, string origin)
    {
        var workflow = Workflow(name);
        Assert.Equal([new Workflows.StepInputView(parameter, "path", producer, parameter, origin)], Step(workflow, consumer).Inputs);
        Assert.Equal([new Workflows.StepOutputView(parameter, expression, origin)], Step(workflow, producer).Outputs);
        Assert.True(workflow.Document.Contains("value: $steps." + producer + ".outputs." + parameter + "\n", StringComparison.Ordinal), workflow.Document);
    }

    [Then(@"^l'ajout de (\d+) entrée links au contrat Order API 1\.3 est proposé : sous la réponse (\d+) de « ([^»]+) », le lien « ([^»]+) » donne à « ([^»]+) » la valeur « ([^»]+) », déduit de (\d+) en-têtes Location$")]
    public void LinksProposed(int entries, string status, string operation, string name, string parameter, string expression, int calls)
    {
        var proposed = previewed!.Links;
        Assert.Equal(ContractFile, proposed.File);
        Expectations.Equal(entries, proposed.Links.Count, proposed.ToString());
        var link = proposed.Links[0];
        Assert.Equal(
            [operation, status, name, calls.ToString(CultureInfo.InvariantCulture)],
            [link.Operation, link.Status, link.TargetId, link.Calls.ToString(CultureInfo.InvariantCulture)]);
        Assert.Equal([new Workflows.LinkParameterView(parameter, expression)], link.Parameters);
        var asked = sources.Edits()[^1];
        Assert.Equal(entries, asked.Count);
        var addition = Assert.IsType<LinkAddition>(asked[0]);
        Assert.Equal(
            [operation, status, name, name],
            [addition.Site.Operation.Value, addition.Site.Status, addition.Link.Heading.Name, addition.Link.Call.Operation]);
        Assert.Equal(new Dictionary<string, string> { [parameter] = expression }, addition.Link.Call.Parameters.ToDictionary(pair => pair.Key, pair => pair.Value));
        Assert.Contains(calls.ToString(CultureInfo.InvariantCulture), addition.Link.Heading.Description, StringComparison.Ordinal);
    }

    [Then(@"^le patch proposé est minimal : (\d+) lignes ajoutées, aucune retirée$")]
    public void MinimalPatch(int added) =>
        Assert.Equal([added, 0], [previewed!.Links.AddedLines, previewed.Links.RemovedLines]);

    [Then(@"le téléchargement du contrat est refusé : ce n'est plus le patch prévisualisé")]
    public void ContractOutdated()
    {
        var outdated = Assert.IsType<ContractLinksOutdatedException>(refusal);
        Assert.Equal(ContractFile, outdated.Contract);
    }

    [Then(@"^le contrat téléchargé est « ([^»]+) », le patch prévisualisé$")]
    public void ContractDownloaded(string name)
    {
        Assert.Null(refusal);
        Assert.Equal(name, downloadedContract!.Name);
        Assert.Equal(previewed!.Links.Digest, ContentDigest.Of(downloadedContract.Content).Value);
        Assert.True(downloadedContract.Content.StartsWith(Contract.Content + "\n", StringComparison.Ordinal), downloadedContract.Content);
    }

    private static List<string> Column(DataTable table) => [table.Header.First(), .. table.Rows.Select(row => row[0])];

    private async Task FetchContract(string digest)
    {
        refusal = null;
        try
        {
            downloadedContract = await contractDownload.DownloadAsync(new DownloadContractLinksQuery(PaymentsTeam, Contract, features.Documents().ToValueList(), digest), TestContext.Current.CancellationToken);
        }
        catch (Exception refused) when (refused is not Xunit.Sdk.XunitException)
        {
            refusal = refused;
        }
    }

    private static Workflows.WorkflowStepView Step(Workflows.ScenarioWorkflowView workflow, string stepId) =>
        workflow.Steps.FirstOrDefault(step => step.StepId == stepId)
            ?? throw new Xunit.Sdk.XunitException("no step " + stepId + " in " + workflow);

    private void Reading(string example, string id, string status)
    {
        orderApi.Parameter("getOrder", example, "orderId", id);
        orderApi.Body("getOrder", example, "/id", id);
        orderApi.Body("getOrder", example, "/status", status);
    }

    private async Task Fetch(string workflowId, Func<string> digest)
    {
        refusal = null;
        try
        {
            downloaded = await download.DownloadAsync(new DownloadScenarioWorkflowQuery(PaymentsTeam, Contract, features.Documents().ToValueList(), workflowId, digest()), TestContext.Current.CancellationToken);
        }
        catch (Exception refused) when (refused is not Xunit.Sdk.XunitException)
        {
            refusal = refused;
        }
    }

    /// <summary>The id of the workflow of that scenario, composed without a preview.</summary>
    private async Task<string> ComposedId(string name) =>
        (await composition.ScenarioAsync(PaymentsTeam, Contract, features.Documents().ToValueList(), TestContext.Current.CancellationToken)).Workflows
            .First(workflow => workflow.Name == name).WorkflowId;

    private static string Reference(string name) => ScenarioReference.Of("features/order-flow.feature", name).Text();

    private Workflows Flows()
    {
        Assert.Null(refusal);
        return previewed!.Workflows;
    }

    private Workflows.ScenarioWorkflowView Workflow(string name) =>
        Flows().Workflows.FirstOrDefault(workflow => workflow.Name == name)
            ?? throw new Xunit.Sdk.XunitException("no workflow for " + name + " in " + Flows());

    private ScenarioWorkflowsPreview.WorkflowDeliveryView Delivery(string name)
    {
        var workflowId = Workflow(name).WorkflowId;
        return previewed!.Deliveries.FirstOrDefault(delivery => delivery.WorkflowId == workflowId)
            ?? throw new Xunit.Sdk.XunitException("no delivery for " + name + " in " + previewed.Deliveries);
    }

    private Workflows.WorkflowStepView Step(string stepId) =>
        Workflow("Payer une commande").Steps.FirstOrDefault(step => step.StepId == stepId)
            ?? throw new Xunit.Sdk.XunitException("no step " + stepId);

    private Workflows.WorkflowStepView StepWithText(string text) =>
        Flows().Workflows.SelectMany(workflow => workflow.Steps).FirstOrDefault(step => step.Text == text)
            ?? throw new Xunit.Sdk.XunitException("no step « " + text + " » in " + Flows());

    private static string? Identifier(Workflows.WorkflowStepView step) =>
        new Dictionary<string, string>
        {
            ["POST /orders"] = "createOrder",
            ["POST /orders/{orderId}/payments"] = "payOrder",
            ["GET /orders/{orderId}"] = "getOrder",
            ["GET /payments/{paymentId}"] = "getPayment",
        }.GetValueOrDefault(step.Operation);

    private static List<string> Lines(Workflows.ScenarioWorkflowView workflow, string key)
    {
        var line = new Regex(@"\Aworkflows\[0\] > steps\[[0-9]+\]" + Regex.Escape(key) + @"(.*)\z", RegexOptions.CultureInvariant);
        return [.. PlainText.Lines(workflow.Document).Select(text => line.Match(text)).Where(found => found.Success).Select(found => found.Groups[1].Value)];
    }
}
