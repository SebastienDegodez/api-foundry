// Bindings of gherkin-traceability.feature: Claire's team space with an in-memory team folder and mappings file, the
// scenarios a step names read by an in-memory scenario reader, generating through the GenerateExamplesFromScenarios use
// case and reading the items in the proposal review (RetrieveProposal) and the links in the scenario coverage
// (TraceScenarios). Scenario names start with their number (S1_…S6_).
using Foundry.Application.TeamSpace;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamSpace;
using Reqnroll;
using Foundry.Infrastructure.Design;

namespace Foundry.UnitTest.GherkinTraceability;

[Binding]
public sealed class GherkinTraceabilitySteps
{
    private const string Gherkin = "gherkin";
    private const string OutsideContract = "OutsideContract";

    private static readonly TeamSpaceId ClaireTeam = new("payments-team");
    private static readonly ProposalId Proposal = new("gherkin-traceability-1");
    private static readonly string[] SevenPastries = ["Croissant", "Eclair", "Tarte", "Chou", "Macaron", "Flan", "Opera"];

    private readonly InMemoryTeamFolder teamFolder = new();
    private readonly InMemoryTeamMappings mappings = new(ClaireTeam);
    private readonly InMemoryContractReader contractReader = new();
    private readonly InMemoryScenarioReader scenarioReader = new();
    private readonly InMemoryProposalRepository proposals = new();
    private readonly List<ExampleSet> writtenFiles = [];
    private readonly ProposeScenarioExamplesUseCase propose;
    private readonly TraceScenariosUseCase trace;
    private readonly RetrieveProposalUseCase retrieveProposal;
    private readonly OrderedDictionary<string, FeatureDocument> features = [];
    private readonly List<string> scenarioNames = [];

    private ProposalReviewViewModel? review;
    private ScenarioCoverage? coverage;
    private Exception? refusal;

    public GherkinTraceabilitySteps()
    {
        var scenarioLinks = new ScenarioLinkSourcesReader(new TeamGherkinMappings(new TeamSpaceMappings(mappings, new NoTeamTrafficMappings())), scenarioReader);
        propose = ScenarioExampleProposals.Of(
            new TeamGenerationSettings(new TeamSpaceSettings(teamFolder, new NoTeamAiChoices())),
            contractReader,
            scenarioLinks,
            new RecordingWriter(writtenFiles),
            new SeededDrawSource(),
            new AdmittingOwnedApis());
        trace = new TraceScenariosUseCase(contractReader, scenarioLinks, Contributor.OfTheTeam);
        retrieveProposal = new RetrieveProposalUseCase(proposals, Contributor.OfTheTeam);
    }

    [Given(@"^l'équipe de Claire a la graine (\d+)$")]
    public void ClairesTeamHasTheSeed(string seed) => teamFolder.Configure(ClaireTeam, seed);

    [Given(@"^le contrat Pastry Orders 1.0 avec « lire une pâtisserie » et « commander une pâtisserie », dont la taille suit « ([^»]+) »$")]
    public void ThePastryOrdersContract(string sizePattern) =>
        contractReader.Prepare(GherkinContracts.Document.Name, GherkinContracts.PastryOrders(sizePattern));

    [Given(@"^Pastry Orders 1\.0 déclare aussi « retirer une pâtisserie », qui ne répond qu'une erreur (\d{3})$")]
    public void ThePastryOrdersContractAlsoRemoves(string errorStatus) =>
        contractReader.Prepare(GherkinContracts.Document.Name, GherkinContracts.PastryOrdersWithRemoval("^(S|M|L)$", errorStatus));

    // S1_Claire relie « Commander un millefeuille » par une référence
    [Given(@"^le fichier « ([^»]+) » avec le scénario « ([^»]+) »$")]
    public void TheFeatureWithTheScenario(string feature, string name) =>
        Scenario(feature, name, [], ["Claire consulte le millefeuille"], ScenarioRows.None());

    [Given(@"^.foundry/mappings.yaml relie la référence « ([^»]+) » à « ([^»]+) »$")]
    public void TheMappingsLinkTheReference(string reference, string operation) =>
        mappings.Reference(reference, GherkinContracts.Operation(operation));

    [When(@"^Claire génère depuis (?:le Gherkin|ce scénario)$")]
    public async Task ClaireGeneratesFromTheGherkin()
    {
        var documents = features.Values.ToList();
        await propose.HandleAsync(new GenerateExamplesFromScenariosQuery(Proposal.Value, ClaireTeam, GherkinContracts.Document, [.. documents]), TestContext.Current.CancellationToken).SubmittedIn(proposals, TestContext.Current.CancellationToken);
        review = await retrieveProposal.HandleAsync(new RetrieveProposalQuery(Proposal, ClaireTeam), TestContext.Current.CancellationToken);
        coverage = await trace.TraceAsync(new TraceScenariosQuery(ClaireTeam, GherkinContracts.Document, [.. documents]), TestContext.Current.CancellationToken);
    }

    [Then(@"^l'exemple produit pour « ([^»]+) » référence « ([^»]+) »$")]
    public void TheExampleOfTheOperationReferences(string operation, string reference) =>
        Assert.Equal(reference, ScenarioOf(GherkinContracts.Operation(operation)).Reference);

    /// <summary>
    /// Foundry changes a repository only through the files of a proposal: none of them may be the feature file. The bytes
    /// on disk are compared by GherkinTraceabilityApiIT.S1.
    /// </summary>
    [Then(@"^le fichier « ([^»]+) » n'est pas modifié$")]
    public void TheFeatureFileIsUnchanged(string feature)
    {
        var proposedPaths = review!.Files.Select(file => file.Path).ToList();
        Assert.False(proposedPaths.Count == 0, "aucun fichier proposé");
        Assert.False(proposedPaths.Contains(feature), string.Join(", ", proposedPaths));
        Assert.Equal(FeatureText(feature, scenarioNames), features[feature].Content);
    }

    // S2_Claire déclare une fois un pas que 7 scénarios emploient
    [Given(@"^le fichier « ([^»]+) » avec 7 scénarios dont le pas est « Claire commande un <pâtisserie> taille S »$")]
    public void TheFeatureWithSevenScenarios(string feature)
    {
        foreach (var pastry in SevenPastries)
        {
            Scenario(feature, "Commander un " + pastry, [], ["Claire commande un " + pastry + " taille S"], ScenarioRows.None());
        }
    }

    [Given(@"^.foundry/mappings.yaml relie le motif « ([^»]+) » à « ([^»]+) »$")]
    public void TheMappingsLinkThePattern(string pattern, string operation) =>
        mappings.Pattern(pattern, GherkinContracts.Operation(operation));

    [Then(@"^les 7 scénarios sont reliés à « ([^»]+) » par « ([^»]+) »$")]
    public void TheSevenScenariosAreLinked(string operation, string origin)
    {
        var links = coverage!.Links
            .Where(link => link.Operation() == GherkinContracts.Operation(operation) && link.Origin().Text() == origin)
            .ToList();
        Assert.Equal(7, links.Count);
    }

    [Then(@"^chaque exemple reprend « name » et « size » du pas, avec l'origine « gherkin » de son scénario$")]
    public void EachExampleTakesTheStepParameters()
    {
        foreach (var pastry in SevenPastries)
        {
            var item = Item(GherkinContracts.OrderPastry, "commander-un-" + pastry.ToLowerInvariant());
            var origin = Gherkin + " features/order-flow.feature#commander-un-" + pastry.ToLowerInvariant();
            Assert.Equal(new ValueProvenance("request.body.name", "\"" + pastry + "\"", origin), Value(item, "request.body.name"));
            Assert.Equal(new ValueProvenance("request.body.size", "\"S\"", origin), Value(item, "request.body.size"));
        }
    }

    /// <summary>
    /// A pattern that starts with <c>{</c> is refused (a quantifier with nothing to repeat), although .NET reads it as a
    /// literal: the size is drawn from nothing else, so the request body leaves it out.
    /// </summary>
    [Then(@"^l'exemple « ([^»]+) » n'écrit aucune taille : le motif « ([^»]+) » n'est pas lu$")]
    public void TheExampleWritesNoSize(string name, string pattern)
    {
        var body = writtenFiles[^1].Stream().Single(example => example.Name() == name).Request().Body!.Json;
        Assert.DoesNotContain("\"size\"", body, StringComparison.Ordinal);
        Assert.DoesNotContain(pattern, body, StringComparison.Ordinal);
    }

    // S3_Le tag de Claire prime sur le motif
    [Given(@"^le fichier « ([^»]+) » avec le scénario « ([^»]+) » tagué « ([^»]+) » dont le pas est « ([^»]+) »$")]
    public void TheFeatureWithTheTaggedScenario(string feature, string name, string tag, string step) =>
        Scenario(feature, name, [tag], [step], ScenarioRows.None());

    [Then(@"^« ([^»]+) » est relié à « ([^»]+) » par « ([^»]+) »$")]
    public void TheScenarioIsLinkedBy(string reference, string operation, string origin)
    {
        var link = coverage!.Links.FirstOrDefault(candidate => candidate.Scenario().Reference().Text() == reference)
            ?? throw new Xunit.Sdk.XunitException("aucun lien pour " + reference + " : " + coverage);
        Assert.Equal(GherkinContracts.Operation(operation), link.Operation());
        Assert.Equal(origin, link.Origin().Text());
    }

    [Then(@"^l'exemple produit pour « ([^»]+) » affiche le lien « ([^»]+) »$")]
    public void TheExampleShowsTheLink(string operation, string link) =>
        Assert.Equal(link, ScenarioOf(GherkinContracts.Operation(operation)).Link);

    // S4_Chaque ligne d'Examples donne un exemple
    [Given(@"^le fichier « ([^»]+) » avec le Scenario Outline « ([^»]+) » et ses lignes :$")]
    public void TheFeatureWithTheOutline(string feature, string name, DataTable rows) =>
        Scenario(
            feature,
            name,
            [],
            ["Claire commande un <name> taille <size>"],
            new ScenarioRows(rows.Rows.Select(row => rows.Header.Select(column => KeyValuePair.Create(column, row[column])).ToList())));

    [Then(@"^(\d+) exemples d'origine « gherkin » sont valides, pour « ([^»]+) » et « ([^»]+) »$")]
    public void ValidExamplesOfTheRows(int count, string first, string second)
    {
        var valid = review!.Items.Where(item => item.Technique == Gherkin && item.Notes.Count == 0).ToList();
        Assert.Equal(count, valid.Count);
        Assert.Equal([first, second], valid.Select(Row).ToList());
    }

    [Then(@"^la ligne « ([^»]+) » donne un exemple marqué invalide sur « ([^»]+) », jamais nominal$")]
    public void TheRowOutsideTheContractIsMarkedInvalid(string row, string path)
    {
        var invalid = review!.Items.FirstOrDefault(item => row == Row(item))
            ?? throw new Xunit.Sdk.XunitException("aucun exemple pour " + row + " : " + string.Join(", ", review.Items));
        Assert.Equal(Gherkin, invalid.Technique);
        Assert.Equal([new ItemNote(path, OutsideContract)], invalid.Notes);
    }

    [Then(@"seuls les exemples valides sont écrits dans le fichier")]
    public void OnlyTheValidExamplesAreWritten() =>
        Assert.Equal(
            ["commander-une-patisserie-1", "commander-une-patisserie-2"],
            writtenFiles[^1].Stream().Select(example => example.Name()).ToList());

    // S5_Une référence orpheline et un scénario non couvert
    [Given(@"^le fichier « ([^»]+) » avec les scénarios « ([^»]+) » et « ([^»]+) »$")]
    public void TheFeatureWithTwoScenarios(string feature, string first, string second)
    {
        Scenario(feature, first, [], ["Claire annule sa commande"], ScenarioRows.None());
        Scenario(feature, second, [], ["Claire suit sa livraison"], ScenarioRows.None());
    }

    [Then(@"aucun exemple n'est produit")]
    public void NoExampleIsProduced() => Assert.Empty(review!.Items);

    [Then(@"^le rapport liste la référence orpheline « ([^»]+) »$")]
    public void TheReportListsTheOrphanReference(string reference) =>
        Assert.Equal([ScenarioReference.Parse(reference)], coverage!.OrphanReferences());

    [Then(@"^le rapport liste les scénarios non couverts « ([^»]+) » et « ([^»]+) »$")]
    public void TheReportListsTheUncoveredScenarios(string first, string second) =>
        Assert.Equal([ScenarioReference.Parse(first), ScenarioReference.Parse(second)], coverage!.UncoveredScenarios());

    // The coverage of the proposal counts them among the scenarios read (E5.2)
    [Then(@"^la proposition signale les scénarios non couverts « ([^»]+) » et « ([^»]+) »$")]
    public void TheProposalReportsTheUncoveredScenarios(string first, string second) =>
        Assert.Equal(
            [new ProposalNote("UncoveredScenario", [first]), new ProposalNote("UncoveredScenario", [second])],
            review!.Notes);

    [Then(@"^la proposition signale le scénario non couvert « ([^»]+) » puis le scénario sans exemple « ([^»]+) »$")]
    public void TheProposalReportsTheUncoveredThenTheScenarioWithoutExample(string uncovered, string withoutExample) =>
        Assert.Equal(
            [new ProposalNote("UncoveredScenario", [uncovered]), new ProposalNote("ScenarioWithoutExample", [withoutExample])],
            review!.Notes);

    // S6_Une référence de Claire prime sur un motif
    [Given(@"^le fichier « ([^»]+) » avec le scénario « ([^»]+) » dont le pas est « ([^»]+) »$")]
    public void TheFeatureWithTheScenarioAndItsStep(string feature, string name, string step) =>
        Scenario(feature, name, [], [step], ScenarioRows.None());

    // S9_Claire ne génère pas depuis plus de 20 fichiers .feature
    [Given(@"^(\d+) fichiers \.feature d'un scénario chacun$")]
    public void FeatureFilesOfOneScenarioEach(int count)
    {
        for (var file = 1; file <= count; file++)
        {
            Scenario("features/order-" + file + ".feature", "Commander " + file, [], ["Claire commande"], ScenarioRows.None());
        }
    }

    [When(@"^Claire tente de générer depuis le Gherkin$")]
    public async Task ClaireTriesToGenerateFromTheGherkin()
    {
        try
        {
            await propose.HandleAsync(new GenerateExamplesFromScenariosQuery(Proposal.Value, ClaireTeam, GherkinContracts.Document, [.. features.Values]), TestContext.Current.CancellationToken)
                .SubmittedIn(proposals, TestContext.Current.CancellationToken);
        }
        catch (Exception refused) when (refused is TooManyScenarioFilesException or ScenarioFileTooLongException)
        {
            refusal = refused;
        }
    }

    [Then(@"^la génération est refusée : au plus (\d+) fichiers \.feature$")]
    public void TheGenerationIsRefusedForTooManyFiles(int most) => Assert.Equal(most, Assert.IsType<TooManyScenarioFilesException>(refusal).Most);

    [Then(@"^aucune proposition n'est faite pour Claire$")]
    public void ClaireHasNoProposal() => Assert.Empty(proposals.AllIn(ClaireTeam));

    // S10_Claire ne génère pas depuis un fichier .feature de plus de 262144 caractères
    [Given(@"^le fichier « ([^»]+) » avec le scénario « ([^»]+) », long de (\d+) caractères$")]
    public void TheFeatureWithTheScenarioOfThatLength(string feature, string name, int length)
    {
        TheFeatureWithTheScenario(feature, name);
        var text = features[feature].Content + "\n# ";
        features[feature] = new FeatureDocument(feature, text + new string('-', length - text.Length));
    }

    [Then(@"^la génération est refusée : « ([^»]+) » dépasse (\d+) caractères$")]
    public void TheGenerationIsRefusedForALongFile(string feature, int longest)
    {
        var refused = Assert.IsType<ScenarioFileTooLongException>(refusal);
        Assert.Equal((feature, longest), (refused.Path, refused.Longest));
    }

    private void Scenario(string feature, string name, IReadOnlyList<string> tags, IReadOnlyList<string> steps, ScenarioRows rows)
    {
        scenarioReader.Prepare(feature, Domain.Design.Scenario.Of(feature, name, tags, steps, rows));
        if (!scenarioNames.Contains(name))
        {
            scenarioNames.Add(name);
        }
        features[feature] = new FeatureDocument(feature, FeatureText(feature, scenarioNames));
    }

    private static string FeatureText(string feature, IEnumerable<string> names) =>
        "Feature: " + feature + "\n" + string.Join("\n", names.Select(name => "  Scenario: " + name));

    private ScenarioProvenance ScenarioOf(OperationKey operation) =>
        review!.Items.FirstOrDefault(item => item.Key.Operation == operation)?.Scenario
            ?? throw new Xunit.Sdk.XunitException(
                "aucun exemple de scénario pour " + operation.Value + " : " + string.Join(", ", review.Items));

    private ProposalReviewViewModel.Item Item(OperationKey operation, string name) =>
        review!.Items.FirstOrDefault(item => item.Key.Operation == operation && item.Key.ItemName.Value == name)
            ?? throw new Xunit.Sdk.XunitException("aucun exemple " + name + " : " + string.Join(", ", review.Items));

    private static ValueProvenance Value(ProposalReviewViewModel.Item item, string path) =>
        item.Values.FirstOrDefault(value => value.Path == path)
            ?? throw new Xunit.Sdk.XunitException("aucune valeur en " + path + " : " + string.Join(", ", item.Values));

    /// <summary>The request body's name and size of an item, written « name, size ».</summary>
    private static string Row(ProposalReviewViewModel.Item item) =>
        Unquoted(Value(item, "request.body.name").Value()) + ", " + Unquoted(Value(item, "request.body.size").Value());

    private static string Unquoted(string json)
    {
        Assert.True(json.StartsWith('"') && json.EndsWith('"'), json);
        return json[1..^1];
    }

    /// <summary>The examples writer: keeps the examples it is given and answers the API's display name.</summary>
    private sealed class RecordingWriter(List<ExampleSet> written) : IApiExamplesWriterGateway
    {

        public ValueTask<string> WriteAsync(ApiIdentity api, ExampleSet examples, CancellationToken cancellationToken) => ValueTask.FromResult(Write(api, examples));
        public string Write(ApiIdentity api, ExampleSet examples)
        {
            written.Add(examples);
            return api.DisplayName();
        }
    }
}
