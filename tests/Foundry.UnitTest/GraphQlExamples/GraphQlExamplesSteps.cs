// Bindings of graphql-examples.feature: the generation enters through ProposeContractExamplesUseCase, the review and the
// delivery through the use cases of the review, with the reader, the writer, the checks and the corrector of production;
// the pipeline through GeneratePipelineExamplesUseCase. That Microcks imports the delivered file and answers its examples is
// proven by the integration tests, on a real Microcks. Scenario names start with their number (S1_…S17_).
using System.Text;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Proposal.Published;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Catalogue;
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
using Foundry.Infrastructure.Proposal;
using Foundry.Infrastructure.Proposals;
using Foundry.Infrastructure.Rejections;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.DecisionJournal;
using Foundry.UnitTest.DeliveredExamples;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.GitHubRepositories;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.PipelineGeneration;
using Foundry.UnitTest.Proposal;
using Foundry.UnitTest.TeamContext;
using Foundry.UnitTest.TeamSpace;
using Reqnroll;
using YamlDotNet.RepresentationModel;

namespace Foundry.UnitTest.GraphQlExamples;

[Binding]
[Scope(Tag = "graphql-examples")]
public sealed class GraphQlExamplesSteps
{
    private const string Film = "QUERY film";
    private const string Nominal = "nominal";
    private const string AnsweredByTheFirst = "MockAnswersFirstExample";
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly ProposalId Proposal = new("proposal-graphql");
    private static readonly Reviewer Ines = new("Inès");

    private static readonly RepositoryBranch Base = new(new RepositoryName(Forge.GitHub, "acme/films-graph"), new BranchName("main"));

    private readonly InMemoryTeamFolder team = new();
    private readonly InMemoryProposalRepository proposals = new();
    private readonly InMemoryPullRequestForge forge = new();
    private readonly InMemoryDecisionJournal decisions = new();
    private readonly InMemoryDeliveredExamplesJournal delivered = new();
    private readonly IDeliverySources deliveries = DeliveryGates.Sources(new YamlRejectionFilter(), new ParsedDeliveryChecks());
    private readonly GeneratedContractReader reader = new(new OpenApiContractReader());

    private ContractDocument schema = FilmsGraph.Schema();
    private ProposedExamples? generated;
    private ProposedExamples? again;
    private PipelineExamples? piped;
    private ConformanceFindings? findings;
    private ContractOverviewViewModel? overview;
    private Exception? refusal;

    [Given("le schéma « films-graph » dont la requête « film » prend « id »")]
    public void TheSchema() => team.Configure(Payments, "4211");

    [Given(@"^le dictionnaire de l'équipe donne le titre de film « ([^»]+) »$")]
    public void TheDictionary(string title) => team.AddDictionary(Payments, "title.csv", "title", [title]);

    [Given("le schéma a aussi un abonnement")]
    public void Subscribes() => schema = FilmsGraph.Schema(types: "type Subscription { reviewAdded(filmId: ID): Review }");

    [Given("le schéma a aussi un type racine d'un autre nom")]
    public void RenamedRoot() => schema = new ContractDocument(schema.Name, FilmsGraph.Schema(mutations: "rename(id: ID!): Film").Content
        .Replace("type Mutation", "type Changes", StringComparison.Ordinal) + "\nschema { query: Query mutation: Changes }");

    [Given("le schéma a aussi une réponse que Microcks prend pour un modèle")]
    public void Templated()
    {
        schema = FilmsGraph.Schema("motto: String!");
        team.AddDictionary(Payments, "motto.csv", "motto", ["{{ now() }}"]);
    }

    [Given("le schéma a aussi une modification « film » qui prend le même « id »")]
    public void SameName() => schema = FilmsGraph.Schema(mutations: "film(id: ID!): Film");

    [Given("le schéma a aussi une requête « named » qui exige le texte « label »")]
    public void RequiredText() => schema = FilmsGraph.Schema("named(label: String!): Rated");

    [Given(@"^le schéma a aussi (\d+) requêtes dont l'énumération a (\d+) valeurs$")]
    public void Many(int queries, int values) => schema = FilmsGraph.Schema(
        string.Join('\n', Enumerable.Range(1, queries).Select(number => $"q{number}(many: Many!): Rated")),
        types: "enum Many { " + string.Join(' ', Enumerable.Range(1, values).Select(number => "V" + number)) + " }");

    [Given("le schéma ne porte pas la ligne « microcksId »")]
    public void Unnamed() => schema = FilmsGraph.Schema(heading: "# films");

    [When("Inès génère les exemples du schéma")]
    public async Task InesGenerates()
    {
        generated = await ProposedAsync([]);
        await new SubmitProposalUseCase(proposals, Contributor.OfTheTeam).HandleAsync(generated.ToSubmission(), Token);
    }

    [When("Inès génère à nouveau les exemples du schéma")]
    public async Task InesGeneratesAgain() => again = await ProposedAsync([]);

    [When(@"^Inès demande la technique « ([^»]+) » pour le schéma$")]
    public async Task InesAsksFor(string technique) =>
        refusal = await Record.ExceptionAsync(async () => generated = await ProposedAsync([Technique.WithText(technique)]));

    [When("le pipeline génère les exemples du même schéma")]
    public async Task ThePipelineGenerates() =>
        piped = await new GeneratePipelineExamplesUseCase(
                new ExampleGenerationReads(Settings(), reader, new YamlApiExamplesWriter(), new SeededDrawSource(), Catalog()),
                new YamlApiMetadataWriter(), new EmptyMetadataFolder(), Contributor.OfTheTeam)
            .GenerateAsync(new GenerateExamplesQuery("proposal-pipeline", Payments, schema), Token);

    [When("Inès charge le schéma")]
    public async Task InesLoads() =>
        refusal = await Record.ExceptionAsync(async () => overview = await new InspectContractUseCase(reader).HandleAsync(new InspectContractQuery(schema), Token));

    [When(@"^elle corrige « ([^»]+) » en « ([^»]+) » dans « ([^»]+) » de « ([^»]+) »$")]
    public async Task SheCorrects(string path, string value, string example, string operation) =>
        await new CorrectItemUseCase(proposals.ToChange(), proposals, decisions,
                new CorrectionSourcesDouble(new FixedDecisionClock(), new ExampleEditing(new ContractValueConformance(), new YamlExampleCorrector())), new CorrectionEvents())
            .HandleAsync(new CorrectItemCommand(Proposal, Payments, Key(operation, example), Ines, new Correction(path, value)), Token);

    [When(@"^elle vérifie la valeur « ([^»]+) » pour « ([^»]+) » dans « ([^»]+) » de « ([^»]+) »$")]
    public async Task SheTypes(string value, string path, string example, string operation) =>
        findings = await new ValidateEditedValueUseCase(proposals, new ContractValueConformance(), Contributor.OfTheTeam)
            .HandleAsync(new ValidateEditedValueQuery(Proposal, Payments, Key(operation, example), new ValueEdit(path, value)), Token);

    [When(@"^elle refuse « ([^»]+) » de « ([^»]+) »$")]
    public async Task SheRejects(string example, string operation) =>
        await new RejectItemUseCase(proposals.ToChange(), proposals, decisions, new FixedDecisionClock())
            .HandleAsync(new RejectItemCommand(Proposal, Payments, Key(operation, example), Ines, new DecisionReason("genre peu demandé")), Token);

    [When("elle accepte les autres exemples")]
    [When("elle accepte tous les exemples")]
    public async Task SheAcceptsTheOthers()
    {
        foreach (var item in (await ReviewAsync()).Items.Where(item => item.Decision == Decision.Pending))
        {
            await new AcceptItemUseCase(proposals.ToChange(), proposals, decisions, new FixedDecisionClock())
                .HandleAsync(new AcceptItemCommand(Proposal, Payments, item.Key, Ines), Token);
        }
    }

    [When("elle ouvre la pull request")]
    public async Task SheOpensThePullRequest()
    {
        forge.Pushes(DeliveredExamplesForge.Pushed);
        await TraceDoubles.OpenPullRequest(proposals, proposals, deliveries, forge,
                AdminBindings.DeclaredAndBound(AdminBindings.Settings(_ => new AllowedRepositories([Base.Repository]))),
                new ProposalRepositoryOwners(new TeamSpaceRepositoryOwners(new NoBindings())),
                TraceDoubles.Journals(decisions, delivered, new FixedDecisionClock(), statuses: new ApiExamplesStatuses()))
            .HandleAsync(new OpenPullRequestCommand(Proposal, Payments, Base, Ines), Token);
    }

    [When("la pull request est fusionnée")]
    public void Merged() => delivered.Settle(Payments, new PullRequestSettled(
        new PullRequestAddress(delivered.Journal(Payments).OpenPullRequests()[0].Address().OriginalString),
        new PullRequestSettlement(PullRequestState.Merged, DateTimeOffset.UnixEpoch)));

    [Then(@"^la page de « ([^»]+) » reconnaît « ([^»]+) » comme relu par « ([^»]+) », avec le statut « (\d+) »$")]
    public async Task ReadAsReviewed(string operation, string example, string reviewer, string status)
    {
        var merged = await MergedAsync(operation, example);
        Assert.Equal((reviewer, status), (merged.ReviewedBy, merged.Status));
    }

    [Then("^les valeurs de « ([^»]+) » de « ([^»]+) » sont (ouvertes|fermées) aux agents$")]
    public async Task ReadableByAgents(string example, string operation, string access)
    {
        var merged = await MergedAsync(operation, example);
        Assert.Equal(access == "ouvertes", new ExampleMaking(new ExampleAnswer(merged.Technique, merged.Status), merged.Origins).IsReadableByAgents());
    }

    /// <summary>What the catalogue receives, joined to an operation as its page does (GraphQlMockViewModel): by the key Microcks gives it.</summary>
    private async Task<MergedExampleFact> MergedAsync(string operation, string example) => Assert.Single(
        (await new MergedExampleList(delivered, new InMemoryMicrocksReadings()).MergedAsync(Token)).Examples,
        fact => fact.Operation == operation && fact.Example == example);

    [Then(@"^« ([^»]+) » a l'exemple « ([^»]+) », avec la variable « ([^»]+) »$")]
    public void HasTheExample(string operation, string example, string variable)
    {
        Assert.Equal([example], Of(operation).Select(item => item.ItemName));
        Assert.Equal([variable], Members(Body(operation, example)["variables"]));
    }

    [Then(@"^sa requête demande « ([^»]+) »$")]
    public void ItAsks(string fields) =>
        Assert.Equal("query film($id: ID!) { film(id: $id) { " + fields + " } }", Text(Body(Film, Nominal)["query"]));

    [Then("sa réponse donne chaque champ demandé, « similar » étant une liste vide où le film reviendrait sur lui-même")]
    public void ItAnswersEverything()
    {
        var film = FilmOfTheResponse();
        Assert.Equal(["id", "title", "genre", "director", "similar"], Members(film));
        Assert.Equal(["id", "name"], Members(film["director"]));
        Assert.Empty(((YamlSequenceNode)film["similar"]).Children);
    }

    [Then("l'identifiant du film de la réponse est celui de la variable")]
    public void TheSameIdentifier() => Assert.Equal(Text(Body(Film, Nominal)["variables"]["id"]), Text(FilmOfTheResponse()["id"]));

    [Then(@"^la valeur « film.title » de la réponse vient du dictionnaire$")]
    public void TheTitleComesFromTheDictionary()
    {
        var title = Value(Of(Film).Single(), "response.body.data.film.title");
        Assert.Equal("\"Le Voyage dans la Lune\"", title.Value);
        Assert.StartsWith("dictionary ", title.Origin, StringComparison.Ordinal);
    }

    [Then("chaque valeur de chaque exemple dit son origine")]
    public void EveryValueHasItsOrigin() => Assert.All(Generated().Items, item =>
    {
        Assert.NotEmpty(item.Values);
        Assert.All(item.Values, value => Assert.NotEmpty(value.Origin));
        Assert.All(item.Values, value => Assert.Matches("^(request\\.body\\.variables|response\\.body\\.data)\\.", value.Path));
    });

    [Then("le fichier APIExamples range l'exemple sous « film », le nom que Microcks attend")]
    public void TheFileNamesTheField() =>
        Assert.Equal(["film", "films", "rated", "search", "node", "addReview"], Members(Operations(Generated().Files)));

    [Then(@"^« ([^»]+) » a les exemples :$")]
    public void TheOperationHas(string operation, Table expected)
    {
        var variable = expected.Header.Last();
        var items = Of(operation);
        Assert.Equal(expected.Rows.Select(row => (row["exemple"], row["technique"])), items.Select(item => (item.ItemName, item.Technique)));
        Assert.All(expected.Rows, row => Assert.Equal(row[variable], Text(Body(operation, row["exemple"])["variables"][variable])));
    }

    [Then(@"^la valeur « genre » des exemples par valeur vient de « ([^»]+) »$")]
    public void EachValueComesFromTheTechnique(string origin) => Assert.All(
        Of("QUERY films").Where(item => item.ItemName != Nominal), item => Assert.Equal(origin, Value(item, "request.body.variables.genre").Origin));

    [Then("la valeur « first » de l'exemple nominal vient du contrat")]
    public void TheDefaultComesFromTheContract()
    {
        var first = Value(Of("QUERY films")[0], "request.body.variables.first");
        Assert.Equal(("10", "contract"), (first.Value, first.Origin));
    }

    [Then(@"^la revue prévient que le mock rend toujours le premier exemple de « ([^»]+) »$")]
    public async Task TheReviewWarns(string operation) =>
        Assert.Contains((operation, AnsweredByTheFirst), (await ReviewAsync()).Notices.Select(notice => (notice.Operation.Value, notice.Reason)));

    [Then(@"^la revue ne prévient de rien pour « ([^»]+) »$")]
    public async Task TheReviewDoesNotWarn(string operation) => Assert.DoesNotContain((await ReviewAsync()).Notices, notice => notice.Operation.Value == operation);

    [Then("les fichiers des deux générations sont identiques")]
    public void TheFilesAreTheSame() => Assert.Equal(Generated().Files, again!.Files);

    [Then("les contrôles de la livraison sont passés")]
    public async Task TheChecksPass()
    {
        var verdict = await VerdictAsync();
        Assert.All(verdict.Checks, check => Assert.Empty(check.Findings));
        Assert.True(verdict.Deliverable);
    }

    [Then("la pull request porte un seul fichier APIExamples")]
    public void OneFile() => Assert.Equal("examples/films-graph-1.0.0.examples.yaml", Delivered().Path);

    [Then(@"^le fichier livré donne le titre « ([^»]+) » à « ([^»]+) » de « ([^»]+) »$")]
    public void TheDeliveredFileGives(string title, string example, string field) =>
        Assert.Equal(title, Text(DeliveredOperations()[field][example]["response"]["body"]["data"]["film"]["title"]));

    [Then(@"^le fichier livré ne garde pas « ([^»]+) » de « ([^»]+) »$")]
    public void TheDeliveredFileLeaves(string example, string field)
    {
        var kept = Members(DeliveredOperations()[field]);
        Assert.Contains(Nominal, kept);
        Assert.DoesNotContain(example, kept);
    }

    [Then("l'archive ZIP porte le même fichier")]
    public async Task TheArchiveHoldsTheSame()
    {
        var archive = await new DownloadExamplesArchiveUseCase(proposals, new ZipArchiveWriter(), Contributor.OfTheTeam)
            .HandleAsync(new DownloadExamplesArchiveQuery(Proposal, Payments), Token);
        using var zip = new System.IO.Compression.ZipArchive(new MemoryStream(archive.Content.ToArray()));
        using var entry = new StreamReader(zip.Entries.Single(found => found.FullName == Delivered().Path).Open(), Encoding.UTF8);
        Assert.Equal(Delivered().Content, await entry.ReadToEndAsync(Token));
    }

    [Then(@"^Foundry répond « ([^»]+) », en précisant « ([^»]+) »$")]
    public void FoundryAnswers(string reason, string detail) =>
        Assert.Equal((reason, detail), findings!.Findings.Select(finding => (finding.Reason.ToString(), finding.Detail.Allowed.Value)).Single());

    [Then("le pipeline produit les mêmes fichiers, octet pour octet")]
    public void TheSameFiles() => Assert.Equal(Generated().Files, piped!.Draft.Files);

    [Then(@"^la génération est refusée car « ([^»]+) » ne s'applique pas à une API GraphQL$")]
    public void TheTechniqueIsRefused(string technique) => Assert.Equal(technique, Assert.IsType<TechniqueNotForGraphQlException>(refusal).Technique);

    [Then(@"^aucun exemple n'est produit pour « ([^»]+) »$")]
    public void NoExampleFor(string operation) => Assert.Empty(Of(operation));

    [Then(@"^le rapport donne la raison « ([^»]+) » pour « ([^»]+) »$")]
    public void TheReportSays(string reason, string operation) =>
        Assert.Contains(reason, Generated().Uncovered.Where(gap => gap.Operation.Value == operation).Select(gap => gap.Reason));

    [Then(@"^« ([^»]+) » garde son exemple$")]
    public void ItKeepsItsExample(string operation) => Assert.Equal(Nominal, Assert.Single(Of(operation)).ItemName);

    [Then(@"^Foundry annonce un schéma GraphQL avec l'opération « ([^»]+) »$")]
    public void ItIsGraphQl(string operation)
    {
        Assert.Null(refusal);
        Assert.Equal(ContractKind.GraphQl, overview!.Kind);
        Assert.Contains(operation, overview.Operations.Select(key => key.Value));
    }

    [Then("la revue annonce les exemples d'une API GraphQL")]
    public async Task TheReviewIsOfGraphQl() => Assert.Equal(ContractProtocol.GraphQl, (await ReviewAsync()).Protocol);

    [Then(@"^la livraison est bloquée car Microcks ne rendrait pas « ([^»]+) » de « ([^»]+) » de « ([^»]+) »$")]
    public async Task TheDeliveryIsBlocked(string place, string example, string operation)
    {
        var verdict = await VerdictAsync();
        Assert.False(verdict.Deliverable);
        Assert.Contains("NotAnsweredAsWritten " + operation + " " + example + ": " + place,
            verdict.Checks.SelectMany(check => check.Findings).Select(finding => finding.Reason + " " + finding.Path + ": " + finding.Detail));
    }

    [Then(@"^la réponse de « ([^»]+) » donne « __typename » « ([^»]+) », demandé par un fragment nommé$")]
    public void ItNamesItsType(string operation, string type)
    {
        var answered = Operations(Generated().Files)[Field(operation)][Nominal]["response"]["body"]["data"][Field(operation)];
        var one = answered is YamlSequenceNode list ? list.Children.Single() : answered;
        Assert.Equal(type, Text(one["__typename"]));
        Assert.EndsWith("{ __typename ...Film_1 } } fragment Film_1 on Film { id title genre director { id name } similar { __typename } }",
            Text(Body(operation, Nominal)["query"]), StringComparison.Ordinal);
    }

    [Then(@"^(\d+) exemples par valeur sont proposés au plus$")]
    public void AtMost(int count) => Assert.InRange(Generated().Items.Count(item => item.Technique == "equivalence-partitions"), 1, count);

    [Then("le schéma est refusé car il manque la ligne « microcksId »")]
    public void TheSchemaIsRefused() => Assert.IsType<GraphQlSchemaUnnamedException>(refusal);

    [Then(@"^la valeur « ([^»]+) » de « ([^»]+) » est signalée à compléter$")]
    public async Task TheValueIsToComplete(string path, string operation) =>
        Assert.Contains((path, "RequiredValueToComplete"), (await ReviewAsync()).Items.Single(item => item.Key.Operation.Value == operation).Notes.Select(note => (note.Path, note.Reason)));

    [Then(@"^les contrôles signalent « ([^»]+) » de « ([^»]+) » de « ([^»]+) », sans bloquer la livraison$")]
    public async Task TheChecksFlag(string place, string example, string operation)
    {
        var verdict = await VerdictAsync();
        Assert.True(verdict.Deliverable);
        Assert.Contains(("BodyOffContract", operation + " " + example, place), verdict.Checks.SelectMany(check => check.Findings).Select(finding => (finding.Reason, finding.Path, finding.Detail)));
    }

    [Then(@"^la requête de « ([^»]+) » attend « ([^»]+) »$")]
    public void TheQueryAwaits(string operation, string variable) =>
        Assert.Contains("(" + variable + ": $" + variable + ")", Text(Body(operation, Nominal)["query"]), StringComparison.Ordinal);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private ValueTask<ProposedExamples> ProposedAsync(IReadOnlyList<Technique> techniques) =>
        ContractExampleProposals.Of(Settings(), reader, new YamlApiExamplesWriter(), Catalog(), new SeededDrawSource())
            .HandleAsync(new GenerateExamplesQuery(Proposal.Value, Payments, schema, techniques), Token);

    private async Task<ProposalReviewViewModel> ReviewAsync() => await RetrieveProposalUseCase
        .WithAcceptance(proposals, ITeamAcceptanceRules.Denied, Contributor.OfTheTeam, new ParsedContractProtocols())
        .HandleAsync(new RetrieveProposalQuery(Proposal, Payments), Token);

    private async Task<DeliveryVerdict> VerdictAsync() =>
        await new CheckDeliveryUseCase(proposals, deliveries, Contributor.OfTheTeam).HandleAsync(new CheckDeliveryQuery(Proposal.Value, Payments), Token);

    private TeamGenerationSettings Settings() => new(new TeamSpaceSettings(team, new NoTeamAiChoices()));

    private static AlgorithmCatalog Catalog() => AlgorithmCatalog.Of(new RegisteredAlgorithmDeclarations().Declared());

    private static ReviewItemKey Key(string operation, string example) => new(new OperationKey(operation), new ItemName(example));

    private ProposedExamples Generated()
    {
        Assert.Null(refusal);
        Assert.NotNull(generated);
        return generated;
    }

    private List<ReviewItemDraft> Of(string operation) => [.. Generated().Items.Where(item => item.Operation.Value == operation)];

    private static ValueDraft Value(ReviewItemDraft item, string path) => Assert.Single(item.Values, value => value.Path == path);

    private SubmittedFile Delivered()
    {
        var file = Assert.Single(Assert.Single(forge.Opened()).Files());
        return new SubmittedFile(file.Path, file.Content);
    }

    private YamlNode DeliveredOperations() => Operations([Delivered()]);

    private YamlNode Body(string operation, string example) => Operations(Generated().Files)[Field(operation)][example]["request"]["body"];

    private YamlNode FilmOfTheResponse() => Operations(Generated().Files)["film"][Nominal]["response"]["body"]["data"]["film"];

    private static string Field(string operation) => operation[(operation.IndexOf(' ', StringComparison.Ordinal) + 1)..];

    private static YamlNode Operations(IEnumerable<SubmittedFile> files)
    {
        var stream = new YamlStream();
        stream.Load(new StringReader(files.Single().Content));
        return stream.Documents[0].RootNode["operations"];
    }

    private static IEnumerable<string?> Members(YamlNode node) => ((YamlMappingNode)node).Children.Keys.Select(Text);

    private static string? Text(YamlNode node) => ((YamlScalarNode)node).Value;

    private sealed class NoBindings : IInstanceBindings
    {
        public ValueTask<RepositoryOwners> OwnersAsync(CancellationToken cancellationToken) => ValueTask.FromResult(RepositoryOwners.None());
    }
}
