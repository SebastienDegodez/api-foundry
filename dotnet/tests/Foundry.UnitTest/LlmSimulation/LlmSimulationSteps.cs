// Bindings of llm-simulation.feature, from scripts/migration/steps2reqnroll.py on LlmSimulationSteps.java: every scenario
// enters through GenerateExamplesUseCase with an OpenAI-compatible contract and reads the outcome in the examples handed to
// the APIExamples writer (request and response bodies, status) and in the proposal review (technique of each item,
// notices). Scenario names start with their number (S1_…S3_).
using System.Globalization;
using System.Text.RegularExpressions;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamSpace;
using Reqnroll;

namespace Foundry.UnitTest.LlmSimulation;

[Binding]
public sealed partial class LlmSimulationSteps
{
    private static readonly TeamSpaceId TeamSpace = new("default");
    private static readonly ProposalId Proposal = new("proposal-llm-simulation");

    /// <summary>The techniques as the scenarios name them, and as the review shows them.</summary>
    private static readonly Dictionary<string, string> Techniques = new()
    {
        ["erreur déclarée"] = "declared-error",
        ["nominal"] = "nominal",
    };

    /// <summary>
    /// The notices as the scenarios read them, and the reason the core returns; the message files of the API hold the text,
    /// asserted by the integration tests.
    /// </summary>
    private static readonly Dictionary<string, string> Notices = new()
    {
        ["réponse en streaming non prise en charge : le contrat ne décrit pas le flux"] = "StreamingNotDescribed",
    };

    private readonly InMemoryContractReader contractReader = new();
    private readonly InMemoryProposalRepository proposals = new();
    private readonly RecordingWriter writer = new();
    private readonly GenerateExamplesUseCase generateExamples;
    private readonly RetrieveProposalUseCase retrieveProposal;

    private OpenAiCompatibleContract? contract;
    private Example? observed;

    public LlmSimulationSteps()
    {
        generateExamples = new GenerateExamplesUseCase(
            new RetrieveGenerationSettingsUseCase(SeededTeamFolder()),
            contractReader,
            writer,
            new SubmitProposalUseCase(proposals),
            AlgorithmCatalog.Of([]),
            new SeededDrawSource());
        retrieveProposal = new RetrieveProposalUseCase(proposals);
    }

    // S1_Karim obtient un exemple nominal pour chaque opération du contrat compatible OpenAI
    [Given(@"^le contrat compatible OpenAI « ([^»]+) » avec la complétion de chat, les embeddings et la liste des modèles$")]
    public void AnOpenAiCompatibleContract(string contractName)
    {
        contract = new OpenAiCompatibleContract(contractName);
        foreach (var operation in new[] { "la complétion de chat", "les embeddings", "la liste des modèles" })
        {
            contract.DeclareOperation(operation);
        }
    }

    [Given(@"^la complétion de chat déclare le message « ([^»]+) » du rôle « ([^»]+) » et la réponse « ([^»]+) » du rôle « ([^»]+) » avec le finish_reason « ([^»]+) »$")]
    public void TheChatCompletionDeclares(string message, string role, string answer, string answerRole, string finishReason) =>
        contract!.DeclareExchange(
            "la complétion de chat",
            ChatRequest(message, role),
            "{\"choices\":[{\"message\":" + ChatMessage(answer, answerRole) + ",\"finish_reason\":" + Quoted(finishReason) + "}]}");

    [Given(@"^les embeddings déclarent pour « ([^»]+) » un vecteur de (\d+) nombres$")]
    public void TheEmbeddingsDeclare(string input, int dimensions)
    {
        var vector = string.Join(',', Enumerable.Range(0, dimensions).Select(index => JavaDouble(index % 100 / 1000.0)));
        contract!.DeclareExchange("les embeddings", "{\"input\":" + Quoted(input) + "}", "{\"data\":[{\"embedding\":[" + vector + "]}]}");
    }

    [Given(@"^la liste des modèles déclare le modèle « ([^»]+) »$")]
    public void TheModelListDeclares(string model) =>
        contract!.DeclareExchange("la liste des modèles", null, "{\"data\":[{\"id\":" + Quoted(model) + "}]}");

    [When(@"Karim génère les exemples du contrat compatible OpenAI")]
    public void KarimGeneratesTheExamples()
    {
        var document = contract!.Document();
        contractReader.Prepare(document.Name, contract.Build());
        generateExamples.Generate(new GenerateExamplesCommand(Proposal.Value, TeamSpace, document));
    }

    [Then(@"chaque opération du contrat compatible OpenAI reçoit un exemple nominal")]
    public void EveryOperationGetsANominalExample()
    {
        var operations = contract!.Build().OperationKeys();
        Assert.True(operations.Count == 3, "le contrat déclare la complétion de chat, les embeddings et les modèles");
        foreach (var operation in operations)
        {
            Assert.Equal(1, ExamplesOf(operation).Count(example => "nominal" == TechniqueOf(example)));
        }
    }

    [Then(@"^l'exemple nominal de la complétion de chat envoie le message « ([^»]+) » du rôle « ([^»]+) » et répond « ([^»]+) » du rôle « ([^»]+) » avec le finish_reason « ([^»]+) »$")]
    public void TheNominalChatCompletionIsCoherent(string message, string role, string answer, string answerRole, string finishReason)
    {
        var nominal = Nominal("la complétion de chat");
        Assert.True(Member(role, message).IsMatch(RequestBody(nominal)), "la requête envoie « " + message + " » du rôle « " + role + " » : " + RequestBody(nominal));
        var response = ResponseBody(nominal);
        Assert.True(Member(answerRole, answer).IsMatch(response), "la réponse « " + answer + " » du rôle « " + answerRole + " » : " + response);
        Assert.True(
            new Regex("\"finish_reason\"\\s*:\\s*" + Regex.Escape(Quoted(finishReason)), RegexOptions.None, TimeSpan.FromSeconds(5)).IsMatch(response),
            "finish_reason « " + finishReason + " » : " + response);
    }

    [Then(@"^l'exemple nominal des embeddings répond pour « ([^»]+) » un vecteur de (\d+) nombres$")]
    public void TheNominalEmbeddingHasItsVector(string input, int dimensions)
    {
        var nominal = Nominal("les embeddings");
        Assert.True(RequestBody(nominal).Contains(Quoted(input), StringComparison.Ordinal), "la requête porte « " + input + " »");
        var vector = Embedding().Match(ResponseBody(nominal));
        Assert.True(vector.Success, "la réponse porte un vecteur");
        Assert.Equal(dimensions, vector.Groups[1].Value.Split(',').Length);
    }

    [Then(@"^l'exemple nominal de la liste des modèles répond le modèle « ([^»]+) »$")]
    public void TheNominalModelListHasTheModel(string model) =>
        Assert.True(
            new Regex("\"id\"\\s*:\\s*" + Regex.Escape(Quoted(model)), RegexOptions.None, TimeSpan.FromSeconds(5)).IsMatch(ResponseBody(Nominal("la liste des modèles"))),
            "le modèle « " + model + " »");

    // S2_Karim obtient un exemple qui reproduit la réponse « quota dépassé » du fournisseur
    [Given(@"^le contrat compatible OpenAI « ([^»]+) » dont la complétion de chat déclare la réponse (\d{3}) « ([^»]+) »$")]
    public void AContractDeclaringAProviderError(string contractName, string status, string message)
    {
        contract = new OpenAiCompatibleContract(contractName);
        contract.DeclareError("la complétion de chat", status, "{\"error\":{\"message\":" + Quoted(message) + ",\"type\":\"insufficient_quota\"}}");
    }

    [Then(@"^un exemple de la complétion de chat reproduit la réponse (\d{3}) « ([^»]+) »$")]
    public void AnExampleReproducesTheProviderError(string status, string message)
    {
        var errors = ExamplesOf(OpenAiCompatibleContract.Operation("la complétion de chat")).Where(example => status == example.Response().Status).ToList();
        Assert.True(errors.Count == 1, "un exemple reproduit la réponse " + status);
        observed = errors[0];
        Assert.True(ResponseBody(observed).Contains(Quoted(message), StringComparison.Ordinal), "la réponse porte « " + message + " »");
    }

    [Then(@"^l'exemple de la réponse (\d{3}) porte la technique « ([^»]+) »$")]
    public void TheProviderErrorExampleCarriesTheTechnique(string status, string technique)
    {
        Assert.NotNull(observed);
        Assert.Equal(Techniques[technique], TechniqueOf(observed));
    }

    // S3_Karim n'obtient aucun exemple de streaming que le contrat ne décrit pas
    [Given(@"^le contrat compatible OpenAI « ([^»]+) » dont la complétion de chat reçoit une demande en streaming \(« stream » à true\) sans que le contrat décrive le flux$")]
    public void AContractWithAnUndescribedStream(string contractName)
    {
        contract = new OpenAiCompatibleContract(contractName);
        contract.OfferStream("la complétion de chat", "{\"stream\":true}");
    }

    [Then(@"aucun exemple de streaming n'est produit pour la complétion de chat")]
    public void NoStreamingExampleIsProduced()
    {
        var streaming = new Regex("\"stream\"\\s*:\\s*true", RegexOptions.None, TimeSpan.FromSeconds(5));
        foreach (var example in ExamplesOf(OpenAiCompatibleContract.Operation("la complétion de chat")))
        {
            Assert.False(example.Request().Body is { } body && streaming.IsMatch(body.Json), example.Name() + " demande le streaming");
            Assert.False(example.Response().Payload is { } payload && payload.MediaType.Value == "text/event-stream", example.Name());
        }
    }

    [Then(@"^le rapport signale « ([^»]+) » pour la complétion de chat$")]
    public void TheReportSignalsTheUndescribedStream(string notice)
    {
        var expected = new ProposalReviewViewModel.Notice(OpenAiCompatibleContract.Operation("la complétion de chat"), Notices[notice]);
        Assert.True(Review().Notices.Contains(expected), "notices : " + Review().Notices);
    }

    private static string RequestBody(Example example) => example.Request().Body?.Json ?? "";

    private static string ResponseBody(Example example) => example.Response().Payload?.Body?.Json ?? "";

    private static Regex Member(string role, string content) =>
        new(
            "\"role\"\\s*:\\s*" + Regex.Escape(Quoted(role)) + "\\s*,\\s*\"content\"\\s*:\\s*" + Regex.Escape(Quoted(content)),
            RegexOptions.None,
            TimeSpan.FromSeconds(5));

    private static string ChatRequest(string message, string role) => "{\"messages\":[" + ChatMessage(message, role) + "]}";

    private static string ChatMessage(string content, string role) => "{\"role\":" + Quoted(role) + ",\"content\":" + Quoted(content) + "}";

    private static string Quoted(string text) => "\"" + text + "\"";

    /// <summary>Java <c>String.valueOf(double)</c> of the small steps of the vector: <c>0.0</c>, <c>0.001</c>, <c>0.099</c>.</summary>
    private static string JavaDouble(double value) =>
        value == Math.Floor(value) ? value.ToString("0.0", CultureInfo.InvariantCulture) : value.ToString("R", CultureInfo.InvariantCulture);

    /// <summary>The team space of these scenarios has a seed (story #32): no outcome of story #83 depends on its value.</summary>
    private static InMemoryTeamFolder SeededTeamFolder()
    {
        var folder = new InMemoryTeamFolder();
        folder.Configure(TeamSpace, "4211");
        return folder;
    }

    [GeneratedRegex("\"embedding\"\\s*:\\s*\\[([^\\]]*)]")]
    private static partial Regex Embedding();

    private Example Nominal(string operation) =>
        ExamplesOf(OpenAiCompatibleContract.Operation(operation)).FirstOrDefault(example => example.Name() == "nominal")
            ?? throw new Xunit.Sdk.XunitException("pas d'exemple nominal pour " + operation);

    private List<Example> ExamplesOf(OperationKey operation)
    {
        Assert.NotNull(writer.Written);
        return [.. writer.Written.Stream().Where(example => example.Operation() == operation)];
    }

    private string TechniqueOf(Example example) =>
        Review().Items
            .Where(item => item.Key.Operation == example.Operation() && item.Key.ItemName.Value == example.Name())
            .Select(item => item.Technique)
            .FirstOrDefault()
            ?? throw new Xunit.Sdk.XunitException("l'exemple " + example.Name() + " n'est pas proposé");

    private ProposalReviewViewModel Review() => retrieveProposal.Handle(new RetrieveProposalQuery(Proposal, TeamSpace));

    /// <summary>
    /// Double of the APIExamples writer: keeps the examples it is asked to write. The real YAML writer is proven by the
    /// integration tests.
    /// </summary>
    private sealed class RecordingWriter : IApiExamplesWriterGateway
    {
        internal ExampleSet? Written { get; private set; }

        public string Write(ApiIdentity api, ExampleSet examples)
        {
            Written = examples;
            return "APIExamples of " + api.DisplayName();
        }
    }
}
