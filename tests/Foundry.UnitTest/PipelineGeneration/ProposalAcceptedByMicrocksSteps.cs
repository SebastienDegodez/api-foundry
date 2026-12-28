// Bindings of proposal-accepted-by-microcks.feature (issue #615): the use case of `foundry generate`
// (the Cli GenerationPipeline sequence) on the three contracts of the microcks-agentic-workflow repository
// (tests/Resources/reference/proposal-accepted-by-microcks), read, written and checked by the real adapters (OpenAPI
// reader, APIExamples writer, delivery checks, draws), none of which does I/O; the team folder is in memory. What Microcks
// itself answers on these proposals is judged outside the suite, against a real Microcks; these scenarios pin what it is
// given: bodies that follow their schema, the media type asked by Accept, a dispatch key of its own per example. Scenario
// names start with their number (S1_…S9_).
using Foundry.Application.TeamSpace;
using Foundry.Infrastructure.ApiMetadata;
using Foundry.Infrastructure.ContractAudits;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Nodes;
using Foundry.Application.Design;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Design;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ApiExamples;
using Foundry.Infrastructure.Checks;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Draws;
using Foundry.Infrastructure.OpenApi;
using Foundry.UnitTest.DeliveryPreview;
using Foundry.UnitTest.DesignAdapters;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamSpace;
using Reqnroll;

namespace Foundry.UnitTest.PipelineGeneration;

[Binding]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ProposalAcceptedByMicrocksSteps
{
    private const string Nominal = "nominal";
    private const string BodiesConform = "bodies-conform";

    private static readonly TeamSpaceId TeamSpace = new("claims-team");

    /// <summary>The checks and the notes as the scenarios name them, and their codes.</summary>
    private static readonly Dictionary<string, string> Checks = new() { ["Corps conformes au contrat"] = BodiesConform };

    /// <summary>
    /// The proposal Foundry wrote for customer-accounts before #615: the nominal without its required customerId and name,
    /// the 404 with an empty body.
    /// </summary>
    private const string CustomerAccountsBeforeTheFix = """
        apiVersion: mocks.microcks.io/v1alpha1
        kind: APIExamples
        metadata:
          name: Customer accounts
          version: "1.0.0"
        operations:
          GET /customers/by-siren/{siren}:
            nominal:
              request:
                parameters:
                  siren: "813 167 061"
              response:
                status: "200"
                mediaType: application/json
                body:
                  siren: "813 167 061"
                  segment: TPE
                  customerSince: "2026-03-19"
                  declaredHeadcount: 22
            declared-error-404:
              request:
                parameters:
                  siren: unknown-siren-404
              response:
                status: "404"
                mediaType: application/json
                body: {}
        """;

    private readonly InMemoryTeamFolder teamFolder = new();
    private readonly List<PipelineRunReport> runs = [];

    private string contractName = string.Empty;
    private string? writtenInstead;

    public ProposalAcceptedByMicrocksSteps() => teamFolder.Configure(TeamSpace, "4211");

    private PipelineRunReport Run => runs[^1];

    // S1, S3, S4, S5, S6, S9
    [Given(@"^le contrat « ([^»]+) » et un espace d'équipe sans dictionnaire ni IA$")]
    public void TheContractAndATeamSpaceWithoutDictionaryNorAi(string contract) => contractName = contract;

    // S2_Karim voit les corps hors schéma listés par les contrôles, sans que l'écriture soit bloquée
    [Given(@"^le contrat « customer-accounts » et une proposition où « nominal » n'a ni « customerId » ni « name » et où « declared-error-404 » a pour corps \{\}$")]
    public void CustomerAccountsAndAProposalWithBodiesOffTheirSchema()
    {
        contractName = "customer-accounts";
        writtenInstead = CustomerAccountsBeforeTheFix;
    }

    // S7_Karim obtient une clé de dispatch que les exemples du contrat ne prennent pas déjà
    [Given(@"^le contrat « ([^»]+) » dont les exemples prennent déjà « ([^»]+) » = « ([^»]+) » et « ([^»]+) » pour « ([^»]+) »$")]
    public void TheContractWhoseExamplesTakeTheseKeys(string contract, string parameter, string first, string second, string operation)
    {
        contractName = contract;
        Assert.Equal([first, second], ContractKeys(operation, parameter).Order(StringComparer.Ordinal));
    }

    // S8_Karim livre à Microcks une proposition dont les corps suivent le contrat et dont chaque exemple a sa clé
    [Given(@"^le contrat « ([^»]+) » et les dictionnaires d'équipe « ([^»]+) »$")]
    public void TheContractAndTheTeamDictionaries(string contract, string dictionaries)
    {
        contractName = contract;
        foreach (var dictionary in dictionaries == "aucun" ? [] : dictionaries.Split(", "))
        {
            var (file, value) = (dictionary.Split(" = ")[0], dictionary.Split(" = ")[1]);
            teamFolder.AddDictionary(TeamSpace, file, file[..file.IndexOf('.', StringComparison.Ordinal)], [value]);
        }
    }

    [When("Karim lance foundry generate")]
    public async Task KarimRunsFoundryGenerate() => runs.Add(await Generate());

    [When("Karim lance foundry generate deux fois avec la même graine")]
    public async Task KarimRunsFoundryGenerateTwice()
    {
        runs.Add(await Generate());
        runs.Add(await Generate());
    }

    // S1_Karim voit nommé le champ obligatoire que rien ne résout, sans valeur inventée
    [Then(@"^le rapport nomme « ([^»]+) » comme valeur obligatoire à compléter dans « ([^»]+) » de « ([^»]+) »$")]
    public void TheReportNamesTheRequiredValueToComplete(string field, string example, string operation) =>
        Assert.Contains(field, NotedFields(operation, example, "RequiredValueToComplete"));

    [Then(@"^la proposition ne contient aucune valeur pour « ([^»]+) » dans « ([^»]+) » de « ([^»]+) »$")]
    public void TheProposalHoldsNoValueFor(string field, string example, string operation) =>
        Assert.DoesNotContain(field, Names(Example(operation, example)["response"]!["body"]));

    [Then(@"^chaque champ obligatoire que le contrôle « ([^»]+) » trouve absent de ce « ([^»]+) » est nommé par le rapport$")]
    public void EveryMissingRequiredFieldIsNamed(string check, string example)
    {
        var verdict = Assert.Single(Run.Verdict.Checks, verdict => verdict.Check == Checks[check]);
        var finding = Assert.Single(verdict.Findings, finding => finding.Path.EndsWith(" " + example, StringComparison.Ordinal));
        var operation = finding.Path[..finding.Path.LastIndexOf(' ')];
        Assert.Equal(
            finding.Detail.Split(", ").Select(field => field[(field.LastIndexOf('.') + 1)..]).Order(StringComparer.Ordinal),
            NotedFields(operation, example, "RequiredValueToComplete").Order(StringComparer.Ordinal));
    }

    // S2
    [Then(@"^le contrôle « ([^»]+) » liste « ([^»]+) » \(([^)]+)\) et « ([^»]+) » \(([^)]+)\)$")]
    public void TheCheckLists(string check, string first, string firstFields, string second, string secondFields)
    {
        var verdict = Assert.Single(Run.Verdict.Checks, verdict => verdict.Check == Checks[check]);
        Assert.Equal("flagged", verdict.Outcome);
        Assert.Equal(
            [(first, firstFields), (second, secondFields)],
            verdict.Findings.Select(finding => (finding.Path[(finding.Path.LastIndexOf(' ') + 1)..], finding.Detail)));
    }

    // S9_Karim voit le contrôle des corps ne lister que le nom d'entreprise laissé à compléter
    [Then(@"^le contrôle « ([^»]+) » liste seulement « ([^»]+) » \(([^)]+)\)$")]
    public void TheCheckListsOnly(string check, string example, string fields)
    {
        var verdict = Assert.Single(Run.Verdict.Checks, verdict => verdict.Check == Checks[check]);
        Assert.Equal("flagged", verdict.Outcome);
        var finding = Assert.Single(verdict.Findings);
        Assert.Equal((example, fields), (finding.Path[(finding.Path.LastIndexOf(' ') + 1)..], finding.Detail));
    }

    [Then("les fichiers de la proposition générée sont écrits")]
    public void TheFilesOfTheGeneratedProposalAreWritten()
    {
        Assert.True(Run.Verdict.Deliverable);
        Assert.NotNull(Run.Export);
        Assert.NotNull(ExamplesFile());
    }

    [Then("les fichiers de la proposition sont écrits")]
    public void TheFilesOfTheProposalAreWritten()
    {
        Assert.True(Run.Verdict.Deliverable);
        Assert.NotNull(Run.Export);
        Assert.Equal(CustomerAccountsBeforeTheFix, ExamplesFile().Content);
    }

    // S3_Karim obtient l'en-tête Accept là où l'opération répond en plusieurs types de média
    [Then(@"^« ([^»]+) » de « ([^»]+) » et de « ([^»]+) » demande « ([^»]+) » par l'en-tête Accept$")]
    public void TheExamplesAskForTheMediaType(string example, string first, string second, string mediaType)
    {
        Assert.Equal(mediaType, (string?)Example(first, example)["request"]!["headers"]?["Accept"]);
        Assert.Equal(mediaType, (string?)Example(second, example)["request"]!["headers"]?["Accept"]);
    }

    [Then(@"^« ([^»]+) » de « ([^»]+) », qui ne répond qu'en JSON, n'a pas d'en-tête Accept$")]
    public void TheExampleOfAJsonOnlyOperationHasNoAccept(string example, string operation)
    {
        Assert.Equal(["application/json"], ResponseMediaTypes(operation, "200"));
        Assert.Null(Example(operation, example)["request"]!["headers"]);
    }

    // S4_Karim retrouve ses booléens requis, avec la même valeur d'une génération à l'autre, signalés à relire
    [Then(@"^« ([^»]+) » et « ([^»]+) » ont une valeur dans « ([^»]+) » de « ([^»]+) »$")]
    public void BothHaveAValue(string first, string second, string example, string operation)
    {
        var body = Example(operation, example)["response"]!["body"]!;
        Assert.IsType<bool>(body[second]!.GetValue<bool>());
        Assert.IsType<bool>(body["openClaims"]![0]![first]!.GetValue<bool>());
    }

    [Then("ces valeurs sont les mêmes aux deux générations")]
    public void TheseValuesAreTheSameInBothGenerations()
    {
        Assert.Equal(2, runs.Count);
        Assert.Equal(Files(runs[0]), Files(runs[1]));
    }

    [Then(@"^le rapport signale « ([^»]+) » et « ([^»]+) » comme valeurs déduites à relire dans « ([^»]+) » de « ([^»]+) »$")]
    public void TheReportFlagsBothDeducedValues(string first, string second, string example, string operation) =>
        Assert.Equal([first, second], NotedFields(operation, example, "DeducedValueToReview").Order(StringComparer.Ordinal));

    // S5_Karim obtient l'identifiant requis numéroté comme un paramètre de chemin, signalé comme valeur générique
    [Then(@"^« ([^»]+) » vaut « ([^»]+) » dans « ([^»]+) » de « ([^»]+) »$")]
    public void TheFieldIsWorth(string field, string value, string example, string operation) =>
        Assert.Equal(value, (string?)Example(operation, example)["response"]!["body"]!["openClaims"]![0]![field]);

    [Then(@"^le rapport signale « ([^»]+) » comme valeur générique dans « ([^»]+) » de « ([^»]+) »$")]
    public void TheReportFlagsTheGenericValue(string field, string example, string operation) =>
        Assert.Equal([field], NotedFields(operation, example, "GenericPlaceholder"));

    // S6_Karim obtient le code d'une erreur déclarée depuis son statut, signalé à relire
    [Then(@"^« ([^»]+) » de « ([^»]+) » répond (\{.*\})$")]
    public void TheErrorAnswers(string example, string operation, string body) =>
        Assert.Equal(YamlJson.Canonical(JsonNode.Parse(body)), YamlJson.Canonical(Example(operation, example)["response"]!["body"]));

    [Then(@"^le rapport signale « ([^»]+) » comme valeur déduite à relire dans « ([^»]+) » de « ([^»]+) »$")]
    public void TheReportFlagsTheDeducedValue(string field, string example, string operation) =>
        Assert.Equal([field], NotedFields(operation, example, "DeducedValueToReview"));

    // S7
    [Then(@"^« ([^»]+) » de « ([^»]+) » prend un autre « ([^»]+) » que ceux des exemples du contrat$")]
    public void TheExampleTakesAnotherKey(string example, string operation, string parameter)
    {
        var taken = (string?)Example(operation, example)["request"]!["parameters"]![parameter];
        Assert.False(string.IsNullOrEmpty(taken));
        Assert.DoesNotContain(taken, ContractKeys(operation, parameter));
    }

    // S8
    [Then(@"^le contrôle « ([^»]+) » réussit$")]
    public void TheCheckPasses(string check) =>
        Assert.Equal("passed", Assert.Single(Run.Verdict.Checks, verdict => verdict.Check == Checks[check]).Outcome);

    [Then("chaque exemple d'une opération qui répond en plusieurs types de média demande le sien par l'en-tête Accept")]
    public void EachExampleOfANegotiatedResponseAsksForItsMediaType()
    {
        foreach (var (operation, name, example) in Examples())
        {
            var response = example["response"]!;
            var negotiated = ResponseMediaTypes(operation, (string)response["status"]!).Count > 1;
            Assert.True(
                negotiated ? (string?)example["request"]!["headers"]?["Accept"] == (string?)response["mediaType"] : example["request"]!["headers"] is null,
                operation + " " + name);
        }
    }

    [Then("aucun exemple ne reprend la clé de dispatch d'un exemple du contrat")]
    public void NoExampleTakesTheDispatchKeyOfAContractExample()
    {
        foreach (var (operation, examples) in Examples().GroupBy(example => example.Operation).Select(group => (group.Key, group.ToList())))
        {
            var keys = examples.Select(example => Key(example.Example)).ToList();
            Assert.Equal(keys.Count, keys.Distinct().Count());
            foreach (var parameter in PathParameters(operation))
            {
                Assert.All(examples, example => Assert.DoesNotContain((string?)example.Example["request"]!["parameters"]![parameter], ContractKeys(operation, parameter)));
            }
        }
    }

    private async Task<PipelineRunReport> Generate()
    {
        var proposals = new InMemoryProposalRepository();
        var checks = new ParsedDeliveryChecks();
        var reads = new ExampleGenerationReads(new TeamGenerationSettings(new TeamSpaceSettings(teamFolder, new NoTeamAiChoices())),
            new OpenApiContractReader(), new Writer(writtenInstead), new DigestDrawSource(), AlgorithmCatalog.Of(new NoAlgorithms().Declared()));
        var proposalName = "proposal-" + runs.Count;
        var read = await new GeneratePipelineExamplesUseCase(reads, new YamlApiMetadataWriter(), new EmptyMetadataFolder(), Contributor.OfTheTeam)
            .GenerateAsync(new GenerateExamplesQuery(proposalName, TeamSpace, Contract()), TestContext.Current.CancellationToken)
            .SubmittedIn(proposals, TestContext.Current.CancellationToken);
        return await PipelineRun.ReportAsync(
            proposals, DeliveryGates.Sources(DeliveryGates.KeepFiles, checks), new FixedArchiveWriter(), new YamlContractOutlines(),
            proposalName, TeamSpace, Contract(), read, TestContext.Current.CancellationToken);
    }

    private ContractDocument Contract() => new("openapi.yaml", File.ReadAllText(ContractPath()));

    private string ContractPath() =>
        Path.Combine(AppContext.BaseDirectory, "PipelineGeneration", "reference", "proposal-accepted-by-microcks", contractName + ".yaml");

    private JsonNode ContractTree() => YamlJson.Read(File.ReadAllText(ContractPath()))!;

    /// <summary>The values the contract's named examples give a path parameter of an operation: the keys Microcks already serves.</summary>
    private IReadOnlyList<string> ContractKeys(string operation, string parameter) =>
        [.. Parameters(operation)
            .Where(declared => (string?)declared["name"] == parameter && (string?)declared["in"] == "path")
            .SelectMany(declared => declared["examples"]?.AsObject().Select(named => (string)named.Value!["value"]!) ?? [])
            .Distinct()];

    private IReadOnlyList<string> PathParameters(string operation) =>
        [.. Parameters(operation).Where(declared => (string?)declared["in"] == "path").Select(declared => (string)declared["name"]!).Distinct()];

    private IEnumerable<JsonNode> Parameters(string operation)
    {
        var item = ContractTree()["paths"]![operation[(operation.IndexOf(' ', StringComparison.Ordinal) + 1)..]]!;
        var verb = item[operation[..operation.IndexOf(' ', StringComparison.Ordinal)].ToLowerInvariant()]!;
        return (verb["parameters"]?.AsArray() ?? []).Concat(item["parameters"]?.AsArray() ?? []).OfType<JsonNode>();
    }

    private IReadOnlyList<string> ResponseMediaTypes(string operation, string status)
    {
        var item = ContractTree()["paths"]![operation[(operation.IndexOf(' ', StringComparison.Ordinal) + 1)..]]!;
        var content = item[operation[..operation.IndexOf(' ', StringComparison.Ordinal)].ToLowerInvariant()]!["responses"]![status]!["content"];
        return [.. content?.AsObject().Select(media => media.Key) ?? []];
    }

    private JsonNode Written() => YamlJson.Read(ExamplesFile().Content)!;

    /// <summary>The examples file of the proposal written: the APIMetadata file of its dispatchers may stand beside it (#626).</summary>
    private ProposedFile ExamplesFile() => Assert.Single(Run.Export!.Files, file => file.Path.EndsWith(".examples.yaml", StringComparison.Ordinal));

    private JsonNode Example(string operation, string name) => Written()["operations"]![operation]![name]!;

    private IEnumerable<(string Operation, string Name, JsonNode Example)> Examples() =>
        Written()["operations"]!.AsObject().SelectMany(operation =>
            operation.Value!.AsObject().Select(example => (operation.Key, example.Key, example.Value!)));

    private static string Key(JsonNode example) =>
        (example["request"]!["parameters"]?.ToJsonString() ?? string.Empty) + " " + ((string?)example["request"]!["headers"]?["Accept"] ?? string.Empty);

    private IReadOnlyList<string> NotedFields(string operation, string example, string reason) =>
        [.. Run.Notes.Notes
            .Where(note => note.Item.Operation.Value == operation && note.Item.ItemName.Value == example && note.Reason == reason)
            .Select(note => note.Path[(note.Path.LastIndexOf('.') + 1)..])];

    private static IReadOnlyList<string> Files(PipelineRunReport run) => [.. run.Export!.Files.Select(file => file.Content)];

    /// <summary>Every property name of a body, at every level.</summary>
    private static IEnumerable<string> Names(JsonNode? node) => node switch
    {
        JsonObject members => members.SelectMany(member => Names(member.Value).Prepend(member.Key)),
        JsonArray items => items.SelectMany(Names),
        _ => [],
    };

    /// <summary>No algorithm declared: the standard techniques need none.</summary>
    private sealed class NoAlgorithms : IAlgorithmDeclarationsGateway
    {

        public ValueTask<IReadOnlyList<DeclaredAlgorithm>> DeclaredAsync(CancellationToken cancellationToken) => ValueTask.FromResult(Declared());
        public IReadOnlyList<DeclaredAlgorithm> Declared() => [];
    }

    /// <summary>The real APIExamples writer, or the file a scenario says Foundry wrote.</summary>
    private sealed class Writer(string? instead) : IApiExamplesWriterGateway
    {

        public async ValueTask<string> WriteAsync(ApiIdentity api, ExampleSet examples, CancellationToken cancellationToken) =>
            instead ?? await new YamlApiExamplesWriter().WriteAsync(api, examples, cancellationToken);
    }
}
