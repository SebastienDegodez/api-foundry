using Foundry.UnitTest.ApiAssignments;
using Foundry.UnitTest.Authorization;
using Foundry.Application.TeamSpace;
using Foundry.Infrastructure.Design;
// Bindings of arazzo-examples.feature: the generation enters through GenerateArazzoExamplesUseCase, wired as the composition
// root wires it, with the team space's seed; Order API 1.3 is in-memory, in the shapes the workflow contracts gateway
// (OrderApiWorkflowContract) and the contract reader of a generation (OrderApiRestContract) answer; the existing Arazzo is
// the table of the scenario (PreparedArazzo). The reading of a real Arazzo document, the swagger-parser reading of the
// contract and the APIExamples writer are proven by the infrastructure and app tests. Scenario names start with their number
// (S1_, S2_).
using System.Text.RegularExpressions;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.ContractAudits;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.ScenarioWorkflows;
using Foundry.UnitTest.TeamSpace;
using Reqnroll;

namespace Foundry.UnitTest.ArazzoExamples;

[Binding]
public sealed class ArazzoExamplesSteps
{
    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");
    private static readonly TeamSpaceId OrdersTeam = new("orders-team");
    private static readonly ApiIdentity OrderApiIdentity = ApiIdentity.Of("Order API", "1.3");
    private static readonly ProposalId Proposal = new("proposal-52");
    private static readonly ContractDocument Contract = new("order-api-1.3.yaml", "openapi: 3.0.3");

    private readonly OrderApiWorkflowContract orderApi = new();
    private readonly OrderApiRestContract restContract = new();
    private readonly PreparedArazzo arazzo = new();
    private readonly InMemoryProposalRepository proposals = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly InMemorySources sources = new();

    private ExampleSet written = new([]);
    private ArazzoExamplesViewModel? completed;
    private Exception? refusal;

    [Given(@"le contrat Order API 1.3 de l'équipe de Claire, avec ses opérations :")]
    public void OrderApi(DataTable operations)
    {
        foreach (var row in operations.Rows)
        {
            orderApi.Operation(row["opération"], row["operationId"], int.Parse(row["succès"], System.Globalization.NumberStyles.AllowLeadingSign, System.Globalization.CultureInfo.InvariantCulture), [], string.Empty);
            restContract.Operation(row["opération"], row["succès"]);
        }
    }

    [Given(@"^le statut d'une commande d'Order API 1.3 est l'un de (.+)$")]
    public void Statuses(string values)
    {
        var statuses = values.TrimEnd(',').Split(',').Select(value => value.Trim()).ToList();
        foreach (var identifier in new[] { "createOrder", "getOrder" })
        {
            orderApi.Enumerate(identifier, "status", statuses);
        }
        restContract.Statuses(statuses);
    }

    [Given(@"^l'exemple accepté « ([^»]+) » de createOrder renvoie l'id ([^ ]+) au statut ([A-Z]+)$")]
    public void AcceptedCreation(string example, string order, string status)
    {
        orderApi.Example("createOrder", example);
        orderApi.Body("createOrder", example, "/id", order);
        orderApi.Body("createOrder", example, "/status", status);
    }

    [Given(@"^l'exemple accepté « ([^»]+) » de getOrder relit ([^ ]+) au statut ([A-Z]+)$")]
    public void AcceptedRead(string example, string order, string status)
    {
        orderApi.Example("getOrder", example);
        orderApi.Parameter("getOrder", example, "orderId", order);
        orderApi.Body("getOrder", example, "/id", order);
        orderApi.Body("getOrder", example, "/status", status);
    }

    [Given(@"^Order API 1\.3 retrouve aussi le paiement d'une commande, « ([^»]+) » d'operationId ([A-Za-z]+), par le paramètre de requête ([A-Za-z]+)$")]
    public void APaymentFoundByQuery(string operation, string identifier, string parameter)
    {
        orderApi.Operation(operation, identifier, 200, [], string.Empty);
        orderApi.Query(identifier, parameter);
        restContract.Operation(operation, "200");
        restContract.Query(operation, parameter);
    }

    [Given(@"^l'exemple accepté « ([^»]+) » de findPayment relit ([^ ]+) et renvoie le paiement ([^ ]+)$")]
    public void AcceptedPaymentSearch(string example, string order, string payment)
    {
        orderApi.Example("findPayment", example);
        orderApi.Parameter("findPayment", example, "orderId", order);
        orderApi.Body("findPayment", example, "/id", payment);
    }

    [Given(@"^l'Arazzo « ([^»]+) » décrit le workflow « ([^»]+) » :$")]
    public void ExistingArazzo(string file, string workflowId, DataTable steps) =>
        arazzo.Describe(file, workflowId, [.. steps.Rows.Select(row => (IReadOnlyDictionary<string, string>)steps.Header.ToDictionary(column => column, column => row[column]))]);

    [Given(@"^l'Arazzo « ([^»]+) » répète ce workflow (\d+) fois, de « flow-1 » à « flow-\d+ »$")]
    public void TheWorkflowRepeated(string file, int count)
    {
        Assert.Equal(file, arazzo.File);
        arazzo.Repeat(count);
    }

    [When(@"Claire génère les exemples du workflow")]
    public async Task ClaireGenerates()
    {
        contractReader.Prepare(Contract.Name, restContract.Contract());
        var folder = new InMemoryTeamFolder();
        folder.Configure(PaymentsTeam, "4211");
        var settings = new TeamGenerationSettings(new TeamSpaceSettings(folder, new NoTeamAiChoices()));
        var workflowContracts = new PreparedWorkflowContracts(orderApi.Contract);
        var draws = new SeededDrawSource();
        var document = new ArazzoDocument(arazzo.File, "arazzo: 1.1.0");
        var generation = new GenerateArazzoExamplesUseCase(
            new ArazzoExampleSourceReader(
                new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), contractReader, Assigned.Nothing),
                settings,
                arazzo,
                workflowContracts,
                contractReader),
            new WrittenExamples(this),
            draws, Contributor.OfTheTeam);
        var reading = new ReadArazzoExamplesUseCase(settings, arazzo, workflowContracts, contractReader, draws);
        try
        {
            await generation.GenerateAsync(new GenerateArazzoExamplesQuery(Proposal, PaymentsTeam, Contract, document), TestContext.Current.CancellationToken).SubmittedIfDrafted(proposals, TestContext.Current.CancellationToken);
            completed = await reading.HandleAsync(new ReadArazzoExamplesQuery(PaymentsTeam, Contract, document), TestContext.Current.CancellationToken);
        }
        catch (ApiOwnedByAnotherTeamException refused)
        {
            refusal = refused;
        }
    }

    [Given(@"^Order API 1\.3 est importée dans Microcks depuis le dépôt de l'équipe des commandes, qui la possède$")]
    public void OrderApiOfTheOrdersTeam()
    {
        sources.ImportApi(
            OrderApiIdentity,
            Contract.Name,
            Contract.Content,
            new ContractOutline(OrderApiIdentity, new OutlineBody(new OperationOutlines([]), new ContractTerms(new ContractReferences([], []), new PropertyNames([])))));
        sources.ImportFrom(OrderApiIdentity, new RepositoryName(Forge.GitHub, "orders/order-api"));
        sources.Bind(OrdersTeam, new RepositoryScope(Forge.GitHub, "orders/*"));
    }

    [Then(@"^la génération est refusée : Order API 1\.3 appartient à l'équipe des commandes$")]
    public void OwnedByAnotherTeam()
    {
        var refused = Assert.IsType<ApiOwnedByAnotherTeamException>(refusal);
        Assert.Equal(OrderApiIdentity, refused.Api);
        Assert.Equal([OrdersTeam], refused.Owner.Teams);
    }

    // S8_Un Arazzo dont aucune étape ne reçoit d'exemple nouveau ne propose rien en revue
    [Then(@"^rien n'est proposé en revue$")]
    public void NothingIsProposed()
    {
        Assert.Equal([], proposals.AllIn(PaymentsTeam));
        Assert.Empty(written.Stream());
    }

    [Then(@"^aucune proposition n'est soumise$")]
    public void NothingSubmitted()
    {
        Assert.Null(completed);
        Assert.Equal([], proposals.AllIn(PaymentsTeam));
        Assert.Empty(written.Stream());
    }

    [Then(@"^(\d+) workflows sont complétés, de « ([^»]+) » à « ([^»]+) », et (\d+) sont comptés comme non lus$")]
    public void TheWorkflowsAreBounded(int count, string first, string last, int unread)
    {
        Assert.NotNull(completed);
        Assert.Equal(
            new object[] { count, first, last, unread },
            new object[] { completed.Workflows.Count, completed.Workflows[0].WorkflowId, completed.Workflows[^1].WorkflowId, completed.UnreadWorkflows });
    }

    [Then(@"^chaque étape des workflows complétés reçoit un exemple, sans signalement$")]
    public void EveryStepIsGivenWithoutFlag()
    {
        Assert.NotNull(completed);
        Assert.All(completed.Workflows.SelectMany(workflow => workflow.Steps), step =>
            Assert.Equal(new object[] { false, string.Empty, string.Empty }, new object[] { string.IsNullOrEmpty(step.Example), step.Flag, step.Detail }));
    }

    [Then(@"chaque étape reçoit un exemple :")]
    public void EachStepReceivesAnExample(DataTable expected) =>
        Assert.Equal(
            [.. expected.Rows.Select(row => expected.Header.Select(column => row[column]).ToList())],
            Steps().Select(step => new List<string> { step.StepId, step.Operation, step.Example, step.Reuse }).ToList());

    [Then(@"^les étapes « ([^»]+) » et « ([^»]+) » prennent ([^ ]+) = ([^ ]+) de « ([^»]+) »$")]
    public void TheStepsTake(string first, string second, string parameter, string value, string expression)
    {
        foreach (var stepId in new[] { first, second })
        {
            Assert.Equal([new ArazzoExamplesViewModel.PropagatedView(parameter, expression, value)], Step(stepId).Values);
        }
        foreach (var stepId in new[] { first, second })
        {
            Assert.Equal(value, ParameterOf(Designed(stepId), parameter));
        }
    }

    [Then(@"^l'étape « ([^»]+) » prend en ([^ ]+) l'id que renvoie l'exemple de « ([^»]+) »$")]
    public void TheStepTakesTheIdentifierOf(string stepId, string parameter, string producer)
    {
        var answered = Field(Designed(producer), "id");
        Assert.True(answered is not null, "l'exemple de " + producer + " renvoie un id");
        Assert.Equal(answered, ParameterOf(Designed(stepId), parameter));
        Assert.Equal(answered, Step(stepId).Values[0].Value);
    }

    [Then(@"^l'exemple de « ([^»]+) » renvoie le statut ([A-Z]+)$")]
    public void TheExampleAnswersTheStatus(string stepId, string status) => Assert.Equal(status, Field(Designed(stepId), "status"));

    [Then(@"^(\d+) exemples nouveaux sont proposés en revue, technique « ([^»]+) »$")]
    public async Task NewExamplesProposed(int count, string technique)
    {
        Assert.True(completed!.Submitted, "une proposition est soumise");
        var review = await new RetrieveProposalUseCase(proposals).HandleAsync(new RetrieveProposalQuery(Proposal, PaymentsTeam), TestContext.Current.CancellationToken);
        Assert.Equal(count, review.Items.Count);
        foreach (var item in review.Items)
        {
            Assert.Equal(technique, item.Technique);
        }
        Assert.Equal(count, written.Stream().Count());
    }

    [Then(@"^l'étape « ([^»]+) » est signalée ([A-Za-z]+), sur « ([^»]+) »$")]
    public void TheStepIsFlagged(string stepId, string flag, string detail)
    {
        Assert.Equal([flag, detail], [Step(stepId).Flag, Step(stepId).Detail]);
        Assert.Equal(string.Empty, Step(stepId).Example);
    }

    [Then(@"^l'étape « ([^»]+) » ne montre ni opération, ni exemple, ni origine$")]
    public void TheFlaggedStepShowsNothing(string stepId) =>
        Assert.Equal([string.Empty, string.Empty, string.Empty], [Step(stepId).Operation, Step(stepId).Example, Step(stepId).Reuse]);

    [Then(@"^l'étape « ([^»]+) » reçoit tout de même un exemple qui relit ([^ ]+)$")]
    public void TheStepStillReceivesAnExample(string stepId, string order)
    {
        Assert.Equal(string.Empty, Step(stepId).Flag);
        Assert.Equal(order, ParameterOf(Designed(stepId), "orderId"));
    }

    [Then(@"^l'étape « ([^»]+) » reçoit l'exemple « ([^»]+) », ([a-z]+)$")]
    public void TheStepReceivesTheExample(string stepId, string example, string reuse) =>
        Assert.Equal([example, reuse], [Step(stepId).Example, Step(stepId).Reuse]);

    [Then(@"^aucun exemple nouveau n'est proposé pour « ([^»]+) »$")]
    public void NoNewExampleFor(string operation) =>
        Assert.Equal([], written.Stream().Where(example => example.Operation().Value == operation).Select(example => example.Name()).ToList());

    private static string? ParameterOf(Example example, string name)
    {
        var found = new System.Text.StringBuilder();
        example.Request().Parameters.ForEach((parameter, value) =>
        {
            if (parameter == name)
            {
                found.Append(value.Json.Replace("\"", string.Empty, StringComparison.Ordinal));
            }
        });
        return found.Length == 0 ? null : found.ToString();
    }

    private static string? Field(Example example, string name)
    {
        var match = Regex.Match(example.Response().Payload?.Body?.Json ?? string.Empty, "\"" + Regex.Escape(name) + "\":\"([^\"]+)\"");
        return match.Success ? match.Groups[1].Value : null;
    }

    private ValueList<ArazzoExamplesViewModel.ArazzoStepView> Steps()
    {
        Assert.NotNull(completed);
        Assert.Single(completed.Workflows);
        return completed.Workflows[0].Steps;
    }

    private ArazzoExamplesViewModel.ArazzoStepView Step(string stepId) =>
        Steps().FirstOrDefault(step => step.StepId == stepId) ?? throw new Xunit.Sdk.XunitException("aucune étape " + stepId + " dans " + completed);

    private Example Designed(string stepId)
    {
        var name = Step(stepId).Example;
        return written.Stream().FirstOrDefault(example => example.Name() == name)
            ?? throw new Xunit.Sdk.XunitException("aucun exemple proposé « " + name + " » pour " + stepId);
    }

    /// <summary>The APIExamples writer: keeps the examples it is given and answers a text naming the API.</summary>
    private sealed class WrittenExamples(ArazzoExamplesSteps steps) : IApiExamplesWriterGateway
    {

        public ValueTask<string> WriteAsync(ApiIdentity api, ExampleSet examples, CancellationToken cancellationToken) => ValueTask.FromResult(Write(api, examples));
        public string Write(ApiIdentity api, ExampleSet examples)
        {
            steps.written = examples;
            return "APIExamples of " + api.DisplayName();
        }
    }
}
