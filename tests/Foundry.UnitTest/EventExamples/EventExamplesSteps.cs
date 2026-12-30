// Bindings of event-examples.feature: the generation enters through ProposeContractExamplesUseCase, the review and the
// delivery through the use cases of the review, with the reader, the writer, the checks and the corrector of production;
// the pipeline through GeneratePipelineExamplesUseCase. That Microcks imports the delivered file and sends its messages is
// proven by the integration tests, on a real Microcks. Scenario names start with their number (S1_…S9_).
using System.Text;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Proposal.Published;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.ApiExamples;
using Foundry.Infrastructure.ApiMetadata;
using Foundry.Infrastructure.Archive;
using Foundry.Infrastructure.Checks;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.ExampleCorrection;
using Foundry.Infrastructure.OpenApi;
using Foundry.Infrastructure.Plugin;
using Foundry.Infrastructure.Proposals;
using Foundry.Infrastructure.Rejections;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.GitHubRepositories;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.PipelineGeneration;
using Foundry.UnitTest.Proposal;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.TeamContext;
using Foundry.UnitTest.TeamSpace;
using Reqnroll;
using YamlDotNet.RepresentationModel;

namespace Foundry.UnitTest.EventExamples;

[Binding]
public sealed class EventExamplesSteps
{
    private const string Created = "SUBSCRIBE orders/created";
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly ProposalId Proposal = new("proposal-events");
    private static readonly Reviewer Ines = new("Inès");

    private static readonly RepositoryBranch Base = new(new RepositoryName(Forge.GitHub, "acme/orders-events"), new BranchName("main"));

    /// <summary>The channel each case of the scenarios adds to the contract.</summary>
    private static readonly Dictionary<string, string> Channels = new(StringComparer.Ordinal)
    {
        ["un canal dont l'adresse porte un paramètre"] =
            "orders/{region}/closed: {parameters: {region: {schema: {type: string}}}, subscribe: {message: {name: OrderClosed, payload: {type: object, properties: {id: {type: integer}}}}}}",
        ["un message décrit en Avro"] =
            "orders/shipped: {subscribe: {message: {name: OrderShipped, schemaFormat: 'application/vnd.apache.avro;version=1.9.0', payload: {type: record, name: Shipped, fields: []}}}}",
        ["un message sans contenu décrit"] = "orders/opened: {subscribe: {message: {name: OrderOpened}}}",
        ["un message d'un autre document"] = "orders/refunded: {subscribe: {message: {$ref: './shared.yaml#/OrderRefunded'}}}",
        ["un texte que Microcks prend pour un modèle"] =
            "orders/templated: {subscribe: {message: {name: OrderTemplated, payload: {type: object, required: [text], properties: {text: {type: string, example: 'see {{ request.body }}'}}}}}}",
    };

    private readonly InMemoryTeamFolder team = new();
    private readonly InMemoryProposalRepository proposals = new();
    private readonly InMemoryPullRequestForge forge = new();
    private readonly IDeliverySources deliveries = DeliveryGates.Sources(new YamlRejectionFilter(), new ParsedDeliveryChecks());
    private readonly GeneratedContractReader reader = new(new OpenApiContractReader());

    private ContractDocument contract = OrdersEvents.Second();
    private ProposedExamples? generated;
    private ProposedExamples? again;
    private PipelineExamples? piped;
    private ConformanceFindings? findings;
    private ContractOverviewViewModel? overview;
    private Exception? refusal;

    [Given(@"^le contrat « orders-events » dont le message « OrderCreated » a un champ « amount » entre 1 et 1000$")]
    public void TheContract() => team.Configure(Payments, "4211");

    [Given(@"^le dictionnaire de l'équipe donne la devise « ([^»]+) »$")]
    public void TheDictionary(string currency) => team.AddDictionary(Payments, "currency.csv", "currency", [currency]);

    [Given(@"^le contrat est écrit en AsyncAPI (\S+)$")]
    public void TheVersion(string version) =>
        contract = version.StartsWith('3') ? OrdersEvents.Third() : OrdersEvents.Second();

    [Given(@"^le contrat a aussi (.+)$")]
    public void TheContractAlsoHas(string channel) => contract = OrdersEvents.Second(Channels[channel]);

    [When("Inès génère les exemples du contrat")]
    public async Task InesGenerates()
    {
        generated = await ProposedAsync([]);
        await new SubmitProposalUseCase(proposals, Contributor.OfTheTeam).HandleAsync(generated.ToSubmission(), TestContext.Current.CancellationToken);
    }

    [When("Inès génère à nouveau les exemples du contrat")]
    public async Task InesGeneratesAgain() => again = await ProposedAsync([]);

    [When(@"^Inès demande la technique « ([^»]+) » pour le contrat$")]
    public async Task InesAsksFor(string technique) =>
        refusal = await Record.ExceptionAsync(async () => await ProposedAsync([Technique.WithText(technique)]));

    [When("le pipeline génère les exemples du même contrat")]
    public async Task ThePipelineGenerates() =>
        piped = await new GeneratePipelineExamplesUseCase(Reads(), new YamlApiMetadataWriter(), new EmptyMetadataFolder(), Contributor.OfTheTeam)
            .GenerateAsync(new GenerateExamplesQuery("proposal-pipeline", Payments, contract), TestContext.Current.CancellationToken);

    [When("Inès charge le contrat")]
    public async Task InesLoads() =>
        overview = await new InspectContractUseCase(reader).HandleAsync(new InspectContractQuery(contract), TestContext.Current.CancellationToken);

    [When(@"^elle corrige « amount » à (\d+) dans « ([^»]+) »$")]
    public async Task SheCorrects(string value, string example) =>
        await new CorrectItemUseCase(proposals.ToChange(), proposals, new InMemoryDecisionJournal(),
                new CorrectionSourcesDouble(new FixedDecisionClock(), new ExampleEditing(new ContractValueConformance(), new YamlExampleCorrector())), new CorrectionEvents())
            .HandleAsync(new CorrectItemCommand(Proposal, Payments, Key(example), Ines,
                new Correction("eventMessage.payload.amount", value)), TestContext.Current.CancellationToken);

    [When(@"^elle vérifie la valeur (\d+) pour « amount » dans « ([^»]+) »$")]
    public async Task SheTypes(string value, string example) =>
        findings = await new ValidateEditedValueUseCase(proposals, new ContractValueConformance(), Contributor.OfTheTeam)
            .HandleAsync(new ValidateEditedValueQuery(Proposal, Payments, Key(example), new ValueEdit("eventMessage.payload.amount", value)), TestContext.Current.CancellationToken);

    [When(@"^elle refuse « ([^»]+) »$")]
    public async Task SheRejects(string example) =>
        await new RejectItemUseCase(proposals.ToChange(), proposals, new InMemoryDecisionJournal(), new FixedDecisionClock())
            .HandleAsync(new RejectItemCommand(Proposal, Payments, Key(example), Ines, new DecisionReason("montant irréaliste")), TestContext.Current.CancellationToken);

    [When(@"^elle accepte « ([^»]+) »$")]
    public async Task SheAccepts(string example) =>
        await new AcceptItemUseCase(proposals.ToChange(), proposals, new InMemoryDecisionJournal(), new FixedDecisionClock())
            .HandleAsync(new AcceptItemCommand(Proposal, Payments, Key(example), Ines), TestContext.Current.CancellationToken);

    [When("elle ouvre la pull request")]
    public async Task SheOpensThePullRequest() =>
        await TraceDoubles.OpenPullRequest(proposals, proposals, deliveries, forge,
                AdminBindings.DeclaredAndBound(AdminBindings.Settings(_ => new AllowedRepositories([Base.Repository]))),
                new ProposalRepositoryOwners(new TeamSpaceRepositoryOwners(new NoBindings())))
            .HandleAsync(new OpenPullRequestCommand(Proposal, Payments, Base, Ines), TestContext.Current.CancellationToken);

    [Then(@"^l'opération « ([^»]+) » a les exemples :$")]
    public void TheOperationHas(string operation, Table expected)
    {
        var items = Of(operation);
        Assert.Equal(expected.Rows.Select(row => (row["exemple"], row["technique"])), items.Select(item => (item.ItemName, item.Technique)));
        Assert.All(expected.Rows.Where(row => row["amount"].Length > 0), row =>
            Assert.Equal(row["amount"], Value(items.Single(item => item.ItemName == row["exemple"]), "amount").Value));
    }

    [Then("la valeur « currency » de chaque exemple vient du dictionnaire")]
    public void CurrencyComesFromTheDictionary() => Assert.All(Generated().Items, item =>
    {
        Assert.Equal("\"EUR\"", Value(item, "currency").Value);
        Assert.StartsWith("dictionary ", Value(item, "currency").Origin, StringComparison.Ordinal);
    });

    [Then("la valeur « channel » de chaque exemple vient du contrat")]
    public void ChannelComesFromTheContract() => Assert.All(Generated().Items, item =>
        Assert.Equal(("\"web\"", "contract"), (Value(item, "channel").Value, Value(item, "channel").Origin)));

    [Then(@"^la valeur « amount » des exemples aux bornes vient de « ([^»]+) »$")]
    public void AmountComesFromTheTechnique(string origin) => Assert.All(Generated().Items.Where(item => item.Technique == "boundary-values"), item =>
        Assert.Equal(origin, Value(item, "amount").Origin));

    [Then("l'en-tête « correlationId » de chaque exemple a une valeur et son origine")]
    public void TheHeaderIsTraced() => Assert.All(Generated().Items, item =>
    {
        var header = Assert.Single(item.Values, value => value.Path == "eventMessage.headers.correlationId");
        Assert.NotEmpty(header.Origin);
        Assert.Equal(header.Value.Trim('"'), Text(Example(Generated().Files, item.Operation.Value, item.ItemName)["eventMessage"]["headers"]["correlationId"]));
    });

    [Then("le fichier APIExamples donne chaque message sous « eventMessage », sans requête ni réponse")]
    public void EachExampleIsAMessage() => Assert.All(Generated().Items, item =>
    {
        var example = (YamlMappingNode)Example(Generated().Files, item.Operation.Value, item.ItemName);
        Assert.Equal(["eventMessage"], example.Children.Keys.Select(Text));
        Assert.Equal(Value(item, "amount").Value, Text(example["eventMessage"]["payload"]["amount"]));
    });

    [Then("aucun exemple ne porte le montant 0 ni le montant 1001")]
    public void NoInvalidAmount()
    {
        Assert.NotEmpty(Generated().Items);
        Assert.DoesNotContain(Generated().Items, item => Value(item, "amount").Value is "0" or "1001");
    }

    [Then("les fichiers des deux générations sont identiques")]
    public void TheFilesAreTheSame() => Assert.Equal(Generated().Files, again!.Files);

    [Then("les contrôles de la livraison sont passés")]
    public async Task TheChecksPass()
    {
        var verdict = await new CheckDeliveryUseCase(proposals, deliveries, Contributor.OfTheTeam).HandleAsync(new CheckDeliveryQuery(Proposal.Value, Payments), TestContext.Current.CancellationToken);
        Assert.True(verdict.Deliverable);
        Assert.All(verdict.Checks, check => Assert.Empty(check.Findings));
    }

    [Then("la pull request porte un seul fichier APIExamples")]
    public void OneFile() => Assert.Equal("examples/orders-events-1.0.0.examples.yaml", Assert.Single(Delivered()).Path);

    [Then(@"^le fichier livré garde « ([^»]+) » avec le montant (\d+) et « ([^»]+) »$")]
    public void TheDeliveredFileKeeps(string corrected, string amount, string accepted)
    {
        var file = new SubmittedFile(Delivered().Single().Path, Delivered().Single().Content);
        var kept = (YamlMappingNode)Operations([file])[Created];
        Assert.Equal([corrected, accepted], kept.Children.Keys.Select(Text));
        Assert.Equal(amount, Text(kept[corrected]["eventMessage"]["payload"]["amount"]));
    }

    [Then("l'archive ZIP porte le même fichier")]
    public async Task TheArchiveHoldsTheSame()
    {
        var archive = await new DownloadExamplesArchiveUseCase(proposals, new ZipArchiveWriter(), Contributor.OfTheTeam)
            .HandleAsync(new DownloadExamplesArchiveQuery(Proposal, Payments), TestContext.Current.CancellationToken);
        using var zip = new System.IO.Compression.ZipArchive(new MemoryStream(archive.Content.ToArray()));
        using var entry = new StreamReader(zip.Entries.Single(found => found.FullName == Delivered().Single().Path).Open(), Encoding.UTF8);
        Assert.Equal(Delivered().Single().Content, await entry.ReadToEndAsync(TestContext.Current.CancellationToken));
    }

    [Then(@"^Foundry répond que la valeur dépasse le maximum (\d+)$")]
    public void TheValueIsAboveTheMaximum(string maximum)
    {
        var finding = Assert.Single(findings!.Findings);
        Assert.Equal(new ConformanceFinding(ConformanceReason.AboveMaximum, maximum), finding);
    }

    [Then("le pipeline produit les mêmes fichiers, octet pour octet")]
    public void TheSameFiles() => Assert.Equal(Generated().Files, piped!.Draft.Files);

    [Then(@"^la génération est refusée car « ([^»]+) » ne s'applique pas à un message$")]
    public void TheTechniqueIsRefused(string technique) => Assert.Equal(technique, Assert.IsType<TechniqueNotForEventsException>(refusal).Technique);

    [Then(@"^aucun exemple n'est produit pour « ([^»]+) »$")]
    public void NoExampleFor(string operation) => Assert.Empty(Of(operation));

    [Then(@"^le rapport donne la raison « ([^»]+) » pour « ([^»]+) »$")]
    public void TheReportSays(string reason, string operation) =>
        Assert.Contains(reason, Generated().Uncovered.Where(gap => gap.Operation.Value == operation).Select(gap => gap.Reason));

    [Then(@"^l'opération « ([^»]+) » garde ses exemples$")]
    public void TheOtherOperationKeeps(string operation) => Assert.Equal(3, Of(operation).Count);

    [Then(@"^Foundry annonce un contrat d'événements avec l'opération « ([^»]+) »$")]
    public void TheContractIsOfEvents(string operation)
    {
        Assert.NotNull(overview);
        Assert.Equal(ContractKind.Events, overview.Kind);
        Assert.Equal([operation], overview.Operations.Select(key => key.Value));
    }

    private ValueTask<ProposedExamples> ProposedAsync(IReadOnlyList<Technique> techniques) =>
        ContractExampleProposals.Of(Settings(), reader, new YamlApiExamplesWriter(), Catalog(), new SeededDrawSource())
            .HandleAsync(new GenerateExamplesQuery(Proposal.Value, Payments, contract, techniques), TestContext.Current.CancellationToken);

    private ExampleGenerationReads Reads() => new(Settings(), reader, new YamlApiExamplesWriter(), new SeededDrawSource(), Catalog());

    private TeamGenerationSettings Settings() => new(new TeamSpaceSettings(team, new NoTeamAiChoices()));

    private static AlgorithmCatalog Catalog() => AlgorithmCatalog.Of(new RegisteredAlgorithmDeclarations().Declared());

    private static ReviewItemKey Key(string example) => new(new OperationKey(Created), new ItemName(example));

    private ProposedExamples Generated()
    {
        Assert.NotNull(generated);
        return generated;
    }

    private List<ReviewItemDraft> Of(string operation) => [.. Generated().Items.Where(item => item.Operation.Value == operation)];

    private static ValueDraft Value(ReviewItemDraft item, string field) => Assert.Single(item.Values, value => value.Path == "eventMessage.payload." + field);

    private ProposedFiles Delivered() => Assert.Single(forge.Opened()).Files();

    private static YamlNode Example(IEnumerable<SubmittedFile> files, string operation, string example) => Operations(files)[operation][example];

    private static YamlNode Operations(IEnumerable<SubmittedFile> files)
    {
        var stream = new YamlStream();
        stream.Load(new StringReader(files.Single().Content));
        return stream.Documents[0].RootNode["operations"];
    }

    private static string? Text(YamlNode node) => ((YamlScalarNode)node).Value;

    private sealed class NoBindings : IInstanceBindings
    {
        public ValueTask<RepositoryOwners> OwnersAsync(CancellationToken cancellationToken) => ValueTask.FromResult(RepositoryOwners.None());
    }
}
