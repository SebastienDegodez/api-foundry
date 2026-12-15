// Bindings of pipeline-dispatchers.feature: the generation of a pipeline (GeneratePipelineExamples) on the Contract Quotes
// contract, read by the real OpenAPI reader and written by the real APIExamples and APIMetadata writers; the folder of the
// API is in memory. The CLI integration tests print the report and write the files; MicrocksDispatchersTests calls the mock.
// Scenario names start with their number (S1_…S8_).
using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using Foundry.Application.Design;
using Foundry.Application.Proposal.Published;
using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ApiExamples;
using Foundry.Infrastructure.ApiMetadata;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.OpenApi;
using Foundry.Infrastructure.Plugin;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.TeamSpace;
using Reqnroll;
using YamlDotNet.RepresentationModel;

namespace Foundry.UnitTest.PipelineGeneration;

[Binding]
[Scope(Tag = "pipeline-dispatchers")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed partial class PipelineDispatchersSteps
{
    private static readonly TeamSpaceId TeamSpace = new("payments-team");

    private readonly InMemoryTeamFolder teamFolder = new();
    private readonly InMemoryMetadataFolder metadataFolder = new();
    private readonly List<Technique> techniques = [];

    private string contract = ContractQuotesContract.Yaml();
    private PipelineExamples? generated;

    [Given(@"^l'équipe de Karim a la graine (\d+)$")]
    public void TheTeamHasTheSeed(string seed) => teamFolder.Configure(TeamSpace, seed);

    [Given(@"^le contrat « ([^»]+) » de Karim$")]
    public void TheContract(string name) => Assert.Equal(ContractQuotesContract.Name, name);

    [Given(@"^les techniques « ([^»]+) », « ([^»]+) » et « ([^»]+) »$")]
    public void TheTechniques(string first, string second, string third) =>
        techniques.AddRange(new[] { first, second, third }.Select(Technique.WithText));

    // S4_Le dispatcher JS de Karim écrit chaque valeur comme une chaîne JSON et finit par le repli
    [Given(@"^le contrat donne « ([^»]+) » comme exemple de l'identifiant de « GET /holders/\{holderId} »$")]
    public void TheContractGivesTheHolderExample(string example) => contract = ContractQuotesContract.WithHolderExample(example);

    // S7_Le dispatcher que Karim a déjà fixé n'est jamais remplacé
    [Given(@"^le fichier « ([^»]+) » du dossier de l'API fixe déjà le dispatcher de « ([^»]+) »$")]
    public void AFileFixesTheDispatcher(string file, string operation) => metadataFolder.Fixes(new OperationKey(operation), file);

    [When("le pipeline de Karim lance la génération")]
    public async Task KarimsPipelineRunsTheGeneration()
    {
        var reads = new ExampleGenerationReads(
            new TeamGenerationSettings(new TeamSpaceSettings(teamFolder, new NoTeamAiChoices())), new OpenApiContractReader(),
            new YamlApiExamplesWriter(), new SeededDrawSource(), AlgorithmCatalog.Of(new RegisteredAlgorithmDeclarations().Declared()));
        generated = await new GeneratePipelineExamplesUseCase(reads, new YamlApiMetadataWriter(), metadataFolder)
            .GenerateAsync(
                new GenerateExamplesQuery("proposal-dispatchers", TeamSpace, new ContractDocument("contract-quotes.yaml", contract), techniques),
                TestContext.Current.CancellationToken);
    }

    // S1_Karim obtient le fichier APIMetadata du contrat à côté de ses exemples
    [Then(@"^le fichier « ([^»]+) » est produit pour l'API « ([^»]+) » en version « ([^»]+) »$")]
    public void TheMetadataFileIsProduced(string path, string name, string version)
    {
        var root = Metadata(path);
        Assert.Equal("mocks.microcks.io/v1alpha1", Scalar(root, "apiVersion"));
        Assert.Equal("APIMetadata", Scalar(root, "kind"));
        var metadata = (YamlMappingNode)root.Children[new YamlScalarNode("metadata")];
        Assert.Equal(name, Scalar(metadata, "name"));
        Assert.Equal(version, Scalar(metadata, "version"));
    }

    [Then(@"^il fixe le dispatcher de (.+), et d'aucune autre opération$")]
    public void ItFixesTheDispatchersOf(string operations) =>
        Assert.Equal(
            Quoted().Matches(operations).Select(match => match.Groups[1].Value).Order(StringComparer.Ordinal),
            Operations().Keys.Order(StringComparer.Ordinal));

    [Then(@"^aucun dispatcher n'est fixé pour « ([^»]+) »(?:, dont Microcks infère le dispatcher)?$")]
    public void NoDispatcherIsFixedFor(string operation)
    {
        Assert.NotNull(generated);
        Assert.DoesNotContain(operation, Operations().Keys);
        Assert.DoesNotContain(generated.Dispatchers.Written, written => written.Operation == operation);
    }

    // S2_La règle déduite pour Karim suit ce que la génération a fait varier
    [Then(@"^la règle déduite pour « ([^»]+) » a pour (première|dernière) ligne « ([^»]+) »$")]
    public void TheDeducedRuleHasTheLine(string operation, string rank, string line)
    {
        var rule = Written(operation).Rule;
        Assert.Equal(line, rank == "première" ? rule[0] : rule[^1]);
    }

    // S3_Karim obtient un dispatcher déclaratif pour un seul critère et un dispatcher JS pour plusieurs
    [Then(@"^le dispatcher de « ([^»]+) » est « ([^»]+) »$")]
    public void TheDispatcherIs(string operation, string dispatcher)
    {
        Assert.Equal(dispatcher, Scalar(Operations()[operation], "dispatcher"));
        Assert.Equal(dispatcher, Written(operation).Dispatcher);
    }

    [Then(@"^le dispatcher JS de « ([^»]+) » compare l'identifiant à « ([^»]+) »$")]
    public void TheJsDispatcherCompares(string operation, string known)
    {
        Assert.Equal("JS", Scalar(Operations()[operation], "dispatcher"));
        Assert.Contains(known + ".includes(", Rules(operation), StringComparison.Ordinal);
    }

    [Then(@"^il finit par « ([^»]+) »$")]
    public void ItEndsWith(string line) =>
        Assert.Equal(line, Rules("GET /holders/{holderId}").Split('\n')[^1]);

    // S5_Karim n'obtient pas l'exemple d'erreur qu'aucune requête du contrat ne distingue
    [Then(@"^« ([^»]+) » n'a aucun exemple « ([^»]+) »$")]
    public void TheOperationHasNoExample(string operation, string example)
    {
        Assert.NotNull(generated);
        Assert.Contains(generated.Draft.Items, item => item.Operation.Value == operation);
        Assert.DoesNotContain(generated.Draft.Items, item => item.Operation.Value == operation && item.ItemName == example);
    }

    [Then(@"^le rapport signale la réponse (\d{3}) de « ([^»]+) » non générée, inatteignable dans un mock : (\w+)$")]
    public void TheReportNamesTheErrorNotGenerated(string status, string operation, string reason)
    {
        Assert.NotNull(generated);
        Assert.Contains(new NotGeneratedErrorViewModel(operation, status, reason), generated.Dispatchers.NotGenerated);
    }

    // S8_Chaque exemple que Karim obtient est atteint par sa propre requête
    [Then("le rapport ne signale aucun exemple qu'aucune requête n'atteint")]
    public void TheReportNamesNoUnreachableExample()
    {
        Assert.NotNull(generated);
        Assert.Empty(generated.Dispatchers.Unreachable);
    }

    // S6_Le rapport de Karim donne en clair la règle déduite
    [Then(@"^le rapport donne la règle déduite de « ([^»]+) », à relire :$")]
    public void TheReportDescribesTheRule(string operation, string rule) =>
        Assert.Equal(rule.Split('\n').Select(line => line.TrimEnd('\r')), Written(operation).Rule);

    // S7_Le dispatcher que Karim a déjà fixé n'est jamais remplacé
    [Then(@"^le rapport signale le dispatcher de « ([^»]+) » déjà fixé dans « ([^»]+) »$")]
    public void TheReportNamesTheFixedDispatcher(string operation, string file)
    {
        Assert.NotNull(generated);
        Assert.Equal([new FixedDispatcherViewModel(operation, file)], generated.Dispatchers.Fixed);
    }

    private WrittenDispatcherViewModel Written(string operation)
    {
        Assert.NotNull(generated);
        return Assert.Single(generated.Dispatchers.Written, written => written.Operation == operation);
    }

    private string Rules(string operation) => Scalar(Operations()[operation], "dispatcherRules");

    private Dictionary<string, YamlMappingNode> Operations()
    {
        var file = MetadataFile();
        if (file is null)
        {
            return [];
        }

        var operations = (YamlMappingNode)Root(file.Content).Children[new YamlScalarNode("operations")];
        return operations.Children.ToDictionary(entry => ((YamlScalarNode)entry.Key).Value!, entry => (YamlMappingNode)entry.Value);
    }

    private YamlMappingNode Metadata(string path)
    {
        var file = MetadataFile();
        Assert.NotNull(file);
        Assert.Equal(path, file.Path);
        return Root(file.Content);
    }

    private SubmittedFile? MetadataFile()
    {
        Assert.NotNull(generated);
        return generated.Draft.Files.SingleOrDefault(file => file.Path.EndsWith(".metadata.yaml", StringComparison.Ordinal));
    }

    private static YamlMappingNode Root(string content)
    {
        var stream = new YamlStream();
        stream.Load(new StringReader(content));
        return (YamlMappingNode)stream.Documents[0].RootNode;
    }

    private static string Scalar(YamlMappingNode node, string key) =>
        ((YamlScalarNode)node.Children[new YamlScalarNode(key)]).Value ?? string.Empty;

    [GeneratedRegex("« ([^»]+) »")]
    private static partial Regex Quoted();

    /// <summary>The APIMetadata files of the API's folder, in memory: the dispatchers they already fix.</summary>
    private sealed class InMemoryMetadataFolder : IApiMetadataFolderGateway
    {
        private readonly List<FixedDispatcher> fixedDispatchers = [];

        public void Fixes(OperationKey operation, string file) => fixedDispatchers.Add(new FixedDispatcher(operation, file));

        public ValueTask<ApiMetadataFolder> ReadAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromResult(new ApiMetadataFolder(fixedDispatchers, [.. fixedDispatchers.Select(found => found.File)]));
    }
}
