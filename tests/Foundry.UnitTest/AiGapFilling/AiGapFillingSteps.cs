// Bindings of ai-gap-filling.feature: Karim's team space with an in-memory team folder and AI choice, generating through
// ProposeContractExamplesUseCase with the AI simulated at its port (SimulatedAiEngine), reading each example's values and origins
// in the proposal review (RetrieveProposalUseCase). The examples file writer lists, per example, its operation and name.
// Scenario names start with their number (S1_…S3_). S2 previews the delivery (PreviewDeliveryUseCase): "Karim prévisualise
// la livraison", "l'exemple de … est dans le fichier …" and "le fichier … porte la mention …".
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.AiProviderAdministration;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamSpace;
using Reqnroll;

namespace Foundry.UnitTest.AiGapFilling;

[Binding]
public sealed class AiGapFillingSteps
{
    private const string Proposal = "ai-gap-filling-1";

    private readonly InMemoryTeamFolder teamFolder = new();
    private readonly InMemoryTeamAiChoices aiChoices = new();
    private readonly SimulatedAiEngine engine = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly InMemoryProposalRepository proposals = new();
    private readonly ProposeContractExamplesUseCase generateExamples;
    private readonly RetrieveProposalUseCase retrieveProposal;
    private readonly PreviewDeliveryUseCase previewDelivery;

    private TeamSpaceId? teamSpace;
    private RestContract? contract;
    private ProposalReviewViewModel? review;
    private DeliveryPreviewViewModel? preview;

    public AiGapFillingSteps()
    {
        generateExamples = new GenerateExamplesBuilder(teamFolder, contractReader, proposals)
            .WritingWith(new ListingWriter())
            .WithAi(aiChoices, engine, new InMemoryAiUsageJournal())
            .Build();
        retrieveProposal = new RetrieveProposalUseCase(proposals);
        previewDelivery = new PreviewDeliveryUseCase(proposals, DeliveryGates.Sources(DeliveryGates.KeepFiles, new ScriptedDeliveryChecks()));
    }

    [Given(@"^l'espace ([a-z-]+) a la graine (\d+) et autorise l'IA « ([^»]+) »$")]
    public void TheSpaceHasTheSeedAndAllowsTheAi(string space, string seed, string provider)
    {
        teamSpace = new TeamSpaceId(space);
        teamFolder.Configure(teamSpace, seed);
        aiChoices.Choose(teamSpace, new AiProvider(provider));
    }

    [Given(@"^l'espace ([a-z-]+) a la graine (\d+) sans IA$")]
    public void TheSpaceHasTheSeedWithoutAi(string space, string seed)
    {
        teamSpace = new TeamSpaceId(space);
        teamFolder.Configure(teamSpace, seed);
    }

    [Given(@"^l'instance active Copilot CLI avec le modèle « ([^»]+) »$")]
    public void TheInstanceEnablesCopilotCliWithTheModel(string model) => engine.Enable(new AiProvider("copilot-cli"), model);

    [Given(@"^l'API Pastry 2.0 où « ([^»]+) » envoie un « price » sans exemple, sans maximum ni dictionnaire$")]
    public void ApiPastryWhosePriceHasNoExampleNoMaximumNoDictionary(string operation)
    {
        AiContracts.Operation(operation);
        contract = AiContracts.PastryWithAPriceWithoutMaximum();
        contractReader.Prepare(AiContracts.Document(contract).Name, contract);
    }

    [Given(@"^l'IA propose ([\d.]+) pour « ([^»]+) »$")]
    public void TheAiProposesTheValueFor(string value, string field) => engine.Proposes(field, value);

    [When(@"Karim génère les exemples de son espace")]
    public async Task KarimGenerates()
    {
        await generateExamples.HandleAsync(new GenerateExamplesCommand(Proposal, teamSpace!, AiContracts.Document(contract!)), TestContext.Current.CancellationToken);
        review = await retrieveProposal.HandleAsync(new RetrieveProposalQuery(new ProposalId(Proposal), teamSpace!), TestContext.Current.CancellationToken);
    }

    [When(@"Karim prévisualise la livraison")]
    public async Task KarimPreviews() => preview = await previewDelivery.HandleAsync(new PreviewDeliveryQuery(new ProposalId(Proposal), teamSpace!), TestContext.Current.CancellationToken);

    [Then(@"^l'exemple de « ([^»]+) » envoie « ([^»]+) » = ([\d.]+)$")]
    public void TheExampleSendsTheValue(string operation, string field, string value) =>
        Assert.Equal(value, Value(AiContracts.Operation(operation), field).Value());

    [Then(@"^l'origine de « ([^»]+) » est « IA » avec le fournisseur « ([^»]+) » et le modèle « ([^»]+) »$")]
    public void TheOriginIsTheAiWithItsProviderAndModel(string field, string provider, string model) =>
        Assert.Equal("ai " + provider + " " + model, Value(AiContracts.CreatePastry, field).Origin());

    [Then(@"^l'exemple de « ([^»]+) » est dans le fichier « ([^»]+) »$")]
    public void TheExampleIsInTheFile(string operation, string path)
    {
        var example = AiContracts.Operation(operation).Value + " nominal";
        Assert.Contains("+" + example, Lines(path));
        foreach (var other in preview!.Files.Where(file => file.Path != path))
        {
            Assert.DoesNotContain("+" + example, Lines(other.Path));
        }
    }

    [Then(@"^le fichier « ([^»]+) » porte la mention « ([^»]+) »$")]
    public void TheFileCarriesTheMention(string path, string mention) => Assert.Equal("+# " + mention, Lines(path)[0]);

    [Then(@"aucun appel IA n'est fait")]
    public void NoAiCallIsMade() => Assert.Empty(engine.Questions());

    [Then(@"^la génération est complète, l'exemple de « ([^»]+) » envoyant « ([^»]+) » = ([\d.]+)$")]
    public void TheGenerationIsCompleteWithTheValue(string operation, string field, string value)
    {
        Assert.Equal(
            ["request.body.name", "request.body.price"],
            review!.Items.SelectMany(item => item.Values).Select(traced => traced.Path).Order(StringComparer.Ordinal));
        TheExampleSendsTheValue(operation, field, value);
    }

    [Then(@"^l'origine du « ([^»]+) » envoyé cite « ([^»]+) »$")]
    public void TheOriginOfTheFieldCites(string field, string origin) =>
        Assert.Equal(origin, Value(AiContracts.CreatePastry, field).Origin());

    private List<string> Lines(string path) =>
        [.. (preview!.Files.FirstOrDefault(file => file.Path == path)
            ?? throw new Xunit.Sdk.XunitException("aucun fichier " + path + " : " + string.Join(", ", preview.Files.Select(file => file.Path)))).Diff
            .Select(line => (line.Kind == DeliveryPreviewViewModel.LineKind.Added ? "+" : " ") + line.Text)];

    private ValueProvenance Value(OperationKey operation, string field)
    {
        var path = "request.body." + field;
        return review!.Items.Where(item => item.Key.Operation == operation).SelectMany(item => item.Values).FirstOrDefault(traced => traced.Path == path)
            ?? throw new Xunit.Sdk.XunitException("aucune valeur en " + path + " : " + review.Items);
    }

    /// <summary>An examples file as the test writer writes it: one line per example, its operation and its name.</summary>
    private sealed class ListingWriter : IApiExamplesWriterGateway
    {

        public ValueTask<string> WriteAsync(ApiIdentity api, ExampleSet examples, CancellationToken cancellationToken) => ValueTask.FromResult(Write(api, examples));
        public string Write(ApiIdentity api, ExampleSet examples) =>
            string.Join("\n", examples.Stream().Select(example => example.Operation().Value + " " + example.Name()));
    }
}
