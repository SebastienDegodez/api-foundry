// Bindings of resource-identifiers.feature (#986): the generation of a pipeline enters through GeneratePipelineExamplesUseCase,
// with the real contract reader and YAML writers. The examples file already delivered is what this generation wrote, its
// identifiers changed, then read back from a folder as « --merge-into » reads it. Scenario names start with their number.
using System.Text.RegularExpressions;
using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ApiExamples;
using Foundry.Infrastructure.ApiMetadata;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.OpenApi;
using Foundry.Infrastructure.Plugin;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.ScenarioWorkflows;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.PipelineGeneration;
using Foundry.UnitTest.TeamSpace;
using Reqnroll;

namespace Foundry.UnitTest.ResourceIdentifiers;

[Binding]
public sealed partial class ResourceIdentifiersSteps : IDisposable
{
    private const string Claims = "claims-api-1.0-with-examples";
    private static readonly TeamSpaceId Team = new("resource-identifiers");

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-resource-identifiers-").FullName;
    private readonly KeptExamples kept = new();

    private string contract = string.Empty;
    private DispatchersViewModel dispatchers = DispatchersViewModel.None;

    private string Delivered => Path.Combine(folder, "claims.examples.yaml");

    [Given(@"^un contrat dont l'identifiant de commande est déclaré « ([^»]+) » et dont la réponse a un exemple « ([^»]+) »$")]
    public void AContractThatImposesTheIdentifier(string declaration, string answer) =>
        contract = $$"""
            openapi: 3.0.3
            info: { title: Order API, version: "2.0" }
            paths:
              /orders/{orderId}:
                get:
                  parameters:
                    - name: orderId
                      in: path
                      required: true
                      schema: { type: string, {{declaration}} }
                  responses:
                    '200':
                      description: The order
                      content:
                        application/json:
                          schema:
                            type: object
                            required: [id, status]
                            properties:
                              id: { type: string }
                              status: { type: string, enum: [PENDING, PAID, SHIPPED] }
                              label: { type: string }
                          example: {{answer}}
            """;

    [When(@"^Karim génère un exemple par état de la commande$")]
    public async Task KarimGeneratesTheStates() => await GenerateAsync("order-api-2.0.yaml", new EmptyMetadataFolder(), Technique.StateTransitions);

    [Then(@"^les (\d+) états sont servis sur (\d+) identifiant\(s\) de la forme « ([^»]+) »$")]
    public void TheStatesAreServedOn(int states, int identifiers, string form)
    {
        var asked = kept.Examples.Select(Asked).ToList();
        Expectations.Equal(states, asked.Count, string.Join(", ", asked));
        Expectations.Equal(identifiers, asked.Distinct().Count(), "commandes demandées : " + string.Join(", ", asked));
        Assert.All(asked, order => Assert.Matches(@"\A" + form + @"\z", order));
    }

    [Then(@"^chaque état répond la commande qu'il demande et garde « ([^»]+) » de l'exemple du contrat$")]
    public void EachStateAnswersTheOrderItAsksFor(string member) =>
        Assert.All(kept.Examples, example =>
        {
            var answer = example.Response().Payload!.Body!.Json;
            Assert.StartsWith("{\"id\":\"" + Asked(example) + "\"", answer, StringComparison.Ordinal);
            Assert.Contains(member, answer, StringComparison.Ordinal);
        });

    [Given(@"^le fichier d'exemples de Claims API déjà livré, où chaque exemple de « GET /claims/\{claimId\} » demande « ([^»]+) »$")]
    public async Task EveryClaimDeliveredOn(string claim) => await DeliverAsync(StateOfAClaim(), NominalClaim(), claim);

    [Given(@"^le fichier d'exemples de Claims API déjà livré, où l'exemple nominal de « GET /claims/\{claimId\} » demande « ([^»]+) »$")]
    public async Task TheNominalClaimDeliveredOn(string claim) => await DeliverAsync(null, NominalClaim(), claim);

    [When(@"^Karim fusionne une nouvelle génération dans ce fichier$")]
    public async Task KarimMerges() => dispatchers = (await GenerateClaimsAsync(DesignModule.ApiFolderMergedInto(Delivered))).Dispatchers;

    [Then(@"^le rapport signale que « ([^»]+) » est servi à la place de ces exemples de « ([^»]+) » :$")]
    public void ServedInPlaceOf(string reached, string operation, DataTable examples)
    {
        Assert.Equal([.. examples.Rows.Select(row => row[0])], dispatchers.Unreachable.Where(example => example.Operation == operation).Select(example => example.Example).ToList());
        Assert.All(dispatchers.Unreachable, example => Assert.Equal(reached, example.Reached));
    }

    [Then(@"^aucune règle n'est écrite pour « ([^»]+) »$")]
    public void NoRuleWritten(string operation) => Assert.DoesNotContain(dispatchers.Written, written => written.Operation == operation);

    [Then(@"^chaque exemple est servi à sa propre requête$")]
    public void EveryExampleIsReached() => Assert.Empty(dispatchers.Unreachable);

    [Then(@"^la règle de « ([^»]+) » contient « ([^»]+) »$")]
    public void TheRuleHolds(string operation, string line) =>
        Assert.Contains(line, Assert.Single(dispatchers.Written, written => written.Operation == operation).Rule);

    public void Dispose() => Directory.Delete(folder, recursive: true);

    private static string Asked(Example example) => example.Request().Parameters.Value("orderId")!.Text();

    /// <summary>Writes the file this generation delivers, with <paramref name="claim"/> in place of the identifier of the examples these find, which must be there.</summary>
    private async Task DeliverAsync(Regex? states, Regex nominal, string claim)
    {
        contract = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Dispatchers", "reference", Claims, Claims + ".yaml"));
        var text = (await GenerateClaimsAsync(new EmptyMetadataFolder())).Draft.Files[0].Content;
        Assert.Equal(states is null ? 0 : 3, states?.Count(text) ?? 0);
        Assert.Equal(1, nominal.Count(text));
        text = states?.Replace(text, match => match.Groups[1].Value + claim + "\n") ?? text;
        File.WriteAllText(Delivered, nominal.Replace(text, match => match.Groups[1].Value + claim + "\n"));
    }

    private Task<PipelineExamples> GenerateClaimsAsync(IApiMetadataFolderGateway apiFolder) =>
        GenerateAsync("claims-api-1.0.yaml", apiFolder, Technique.Nominal, Technique.DeclaredError, Technique.StateTransitions);

    private async Task<PipelineExamples> GenerateAsync(string file, IApiMetadataFolderGateway apiFolder, params Technique[] techniques)
    {
        var team = new InMemoryTeamFolder();
        team.Configure(Team, "4211");
        var reads = new ExampleGenerationReads(
            new TeamGenerationSettings(new TeamSpaceSettings(team, new NoTeamAiChoices())), new OpenApiContractReader(),
            kept, new SeededDrawSource(), AlgorithmCatalog.Of(new RegisteredAlgorithmDeclarations().Declared()));
        return await new GeneratePipelineExamplesUseCase(reads, new YamlApiMetadataWriter(), apiFolder, Contributor.OfTheTeam).GenerateAsync(
            new GenerateExamplesQuery("resource-identifiers", Team, new ContractDocument(file, contract), [.. techniques]),
            TestContext.Current.CancellationToken);
    }

    [GeneratedRegex(@"(state\.transitions status \w+:\s+request:\s+parameters:\s+claimId: )CL-[0-9]{1,6}\n")]
    private static partial Regex StateOfAClaim();

    [GeneratedRegex(@"(  GET /claims/\{claimId\}:\s+nominal:\s+request:\s+parameters:\s+claimId: )CL-[0-9]{1,6}\n")]
    private static partial Regex NominalClaim();

    /// <summary>The examples writer: writes the YAML and keeps the examples it is given.</summary>
    private sealed class KeptExamples : IApiExamplesWriterGateway
    {
        internal IReadOnlyList<Example> Examples { get; private set; } = [];

        public ValueTask<string> WriteAsync(ApiIdentity api, ExampleSet examples, CancellationToken cancellationToken)
        {
            Examples = [.. examples.Stream()];
            return new YamlApiExamplesWriter().WriteAsync(api, examples, cancellationToken);
        }
    }
}
