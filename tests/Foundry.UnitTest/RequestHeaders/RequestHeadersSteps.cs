// Bindings of request-headers.feature: the generation of a pipeline (GeneratePipelineExamples) on the Payments contract, read
// by the real OpenAPI reader and written by the real APIExamples and APIMetadata writers; the examples are read back from
// the file. MicrocksRequiredHeadersTests calls the mock. Scenario names start with their number (S1_…S15_).
using System.Diagnostics.CodeAnalysis;
using Foundry.Application.Design;
using Foundry.Application.Proposal.Published;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ApiExamples;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.OpenApi;
using Foundry.Infrastructure.Plugin;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.PipelineGeneration;
using Foundry.UnitTest.TeamSpace;
using Reqnroll;
using YamlDotNet.RepresentationModel;

namespace Foundry.UnitTest.RequestHeaders;

[Binding]
[Scope(Tag = "request-headers")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class RequestHeadersSteps : IDisposable
{
    private static readonly TeamSpaceId TeamSpace = new("payments-team");

    private readonly InMemoryTeamFolder teamFolder = new();
    private readonly string folder = Directory.CreateTempSubdirectory("foundry-request-headers-").FullName;
    private string seed = string.Empty;
    private PipelineExamples? generated;

    private string DeliveredFile => Path.Combine(folder, "payments.examples.yaml");

    [Given(@"^l'équipe de Nadia a la graine (\d+)$")]
    public void TheTeamHasTheSeed(string number) => teamFolder.Configure(TeamSpace, seed = number);

    [Given(@"^le contrat « ([^»]+) » de Nadia$")]
    public void TheContract(string name) => Assert.Equal(PaymentsContract.Name, name);

    [Given(@"^le dictionnaire « ([^»]+) » de Nadia donne « ([^»]+) » au champ « ([^»]+) »$")]
    public void TheDictionaryGives(string file, string value, string field) => teamFolder.AddDictionary(TeamSpace, file, field, [value]);

    [Given(@"^l'équipe de Nadia génère des exemples « ([^»]+) »$")]
    public void TheTeamGenerates(string mode) => teamFolder.Configure(TeamSpace, seed, ExamplesMode.Configured(mode));

    [Given(@"^le fichier d'exemples livré de Nadia tient déjà des exemples « nominal » sans en-tête$")]
    public void TheDeliveredFileHoldsTheNominal() => File.WriteAllText(DeliveredFile, PaymentsContract.DeliveredExamples);

    [When("Nadia génère les exemples")]
    public async Task NadiaGenerates() => generated = await GenerateAsync(new EmptyMetadataFolder());

    [When("Nadia génère les exemples et les fusionne dans ce fichier")]
    public async Task NadiaMerges() => generated = await GenerateAsync(DesignModule.ApiFolderMergedInto(DeliveredFile));

    [Then(@"^« ([^»]+) » de « ([^»]+) » envoie l'en-tête « ([^»]+) » avec un UUID d'origine « ([^»]+) »$")]
    public void ItSendsAUuid(string example, string operation, string header, string origin)
    {
        var sent = Header(example, operation, header);
        Assert.True(Guid.TryParse(sent, out _), sent);
        Assert.Equal(new ValueDraft("request.headers." + header, "\"" + sent + "\"", origin), Traced(example, operation, header));
    }

    [Then(@"^« ([^»]+) » de « ([^»]+) » envoie l'en-tête « ([^»]+) » avec « ([^»]+) » d'origine « ([^»]+) »$")]
    public void ItSends(string example, string operation, string header, string value, string origin)
    {
        Assert.Equal(value, Header(example, operation, header));
        Assert.Equal(new ValueDraft("request.headers." + header, "\"" + value + "\"", origin), Traced(example, operation, header));
    }

    [Then(@"^« ([^»]+) » de « ([^»]+) » envoie le seul en-tête « ([^»]+) », en plus de « ([^»]+) », avec « ([^»]+) »$")]
    public void ItSendsOnly(string example, string operation, string header, string other, string value)
    {
        Assert.Equal([header, other], Members(example, operation, "headers").Keys);
        Assert.Equal(value, Header(example, operation, header));
    }

    [Then(@"^« ([^»]+) » de « ([^»]+) » envoie l'en-tête « ([^»]+) »$")]
    public void ItSendsTheHeader(string example, string operation, string header) => Assert.NotNull(Header(example, operation, header));

    [Then(@"^« ([^»]+) » de « ([^»]+) » n'envoie pas l'en-tête « ([^»]+) »$")]
    public void ItDoesNotSendTheHeader(string example, string operation, string header) => Assert.Null(Header(example, operation, header));

    [Then(@"^« ([^»]+) » de « ([^»]+) » envoie le paramètre « ([^»]+) » avec « ([^»]+) »$")]
    public void ItSendsTheParameter(string example, string operation, string parameter, string value) =>
        Assert.Equal(value, Members(example, operation, "parameters").GetValueOrDefault(parameter));

    [Then("aucun dictionnaire n'est signalé inutilisé")]
    public void NoDictionaryIsUnused() => Assert.Empty(Generated().Draft.Notes);

    [Then(@"^« ([^»]+) » de « ([^»]+) » répond (\d{3}) sans l'en-tête « ([^»]+) »$")]
    public void ItAnswersWithoutTheHeader(string example, string operation, string status, string header)
    {
        Assert.Equal(status, ((YamlScalarNode)Example(example, operation)["response"]["status"]).Value);
        Assert.Null(Header(example, operation, header));
    }

    [Then(@"^« ([^»]+) » de « ([^»]+) » ne trace aucune valeur pour l'en-tête « ([^»]+) »$")]
    public void ItTracesNoValue(string example, string operation, string header) => Assert.Null(Traced(example, operation, header));

    [Then(@"^« ([^»]+) » a pour seul exemple « ([^»]+) »$")]
    public void TheOnlyExampleIs(string operation, string example) => Assert.Equal([example], Names(operation));

    [Then(@"^« ([^»]+) » n'a aucun exemple « ([^»]+) »$")]
    public void ThereIsNoExample(string operation, string example)
    {
        Assert.Contains("nominal", Names(operation));
        Assert.DoesNotContain(example, Names(operation), StringComparer.OrdinalIgnoreCase);
    }

    [Then(@"^« ([^»]+) » de « ([^»]+) » signale l'en-tête « ([^»]+) » « ([^»]+) »$")]
    public void ItNotesTheHeader(string example, string operation, string header, string reason) =>
        Assert.Equal([new NoteDraft("request.headers." + header, reason)], Item(example, operation).Notes);

    [Then(@"^aucun exemple de « ([^»]+) » n'envoie l'en-tête « ([^»]+) »$")]
    public void NoExampleSends(string operation, string header) =>
        Assert.All(Names(operation), example => Assert.Null(Header(example, operation, header)));

    [Then(@"^« ([^»]+) » de « ([^»]+) » omet le paramètre « ([^»]+) » et envoie l'en-tête « ([^»]+) »$")]
    public void ItOmitsTheParameter(string example, string operation, string parameter, string header)
    {
        Assert.DoesNotContain(parameter, Members(example, operation, "parameters").Keys);
        Assert.NotNull(Header(example, operation, header));
    }

    [Then(@"^« ([^»]+) » de « ([^»]+) » omet l'en-tête « ([^»]+) » et envoie le paramètre « ([^»]+) »$")]
    public void ItOmitsTheHeader(string example, string operation, string header, string parameter)
    {
        Assert.Null(Header(example, operation, header));
        Assert.Contains(parameter, Members(example, operation, "parameters").Keys);
    }

    [Then(@"^le dispatcher « ([^»]+) » de « ([^»]+) » suit la règle :$")]
    public void TheDispatcherFollows(string dispatcher, string operation, string rule)
    {
        var written = Assert.Single(Generated().Dispatchers.Written, written => written.Operation == operation);
        Assert.Equal(dispatcher, written.Dispatcher);
        Assert.Equal(rule.Split('\n').Select(line => line.TrimEnd('\r')), written.Rule);
    }

    [Then("aucun exemple n'est signalé hors d'atteinte de sa propre requête")]
    public void NoExampleIsUnreachable() => Assert.Empty(Generated().Dispatchers.Unreachable);

    [Then(@"^« ([^»]+) » de « ([^»]+) » est signalé hors d'atteinte, « ([^»]+) » répond à sa place$")]
    public void ItIsUnreachable(string example, string operation, string reached) =>
        Assert.Equal([new UnreachableExampleViewModel(operation, example, reached)], Generated().Dispatchers.Unreachable.Where(found => found.Operation == operation));

    [Then(@"^aucun dispatcher n'est écrit pour « ([^»]+) »$")]
    public void NoDispatcherIsWritten(string operation) =>
        Assert.DoesNotContain(Generated().Dispatchers.Written, written => written.Operation == operation);

    public void Dispose() => Directory.Delete(folder, recursive: true);

    private async Task<PipelineExamples> GenerateAsync(IApiMetadataFolderGateway metadata)
    {
        var reads = new ExampleGenerationReads(
            new TeamGenerationSettings(new TeamSpaceSettings(teamFolder, new NoTeamAiChoices())), new OpenApiContractReader(),
            new YamlApiExamplesWriter(), new SeededDrawSource(), AlgorithmCatalog.Of(new RegisteredAlgorithmDeclarations().Declared()));
        return await new GeneratePipelineExamplesUseCase(reads, DesignModule.ApiMetadataWriter(), metadata, Contributor.OfTheTeam)
            .GenerateAsync(
                new GenerateExamplesQuery("proposal-headers", TeamSpace, new ContractDocument("payments.yaml", PaymentsContract.Yaml), []),
                TestContext.Current.CancellationToken);
    }

    private PipelineExamples Generated()
    {
        Assert.NotNull(generated);
        return generated;
    }

    private List<string> Names(string operation) =>
        [.. Generated().Draft.Items.Where(item => item.Operation.Value == operation).Select(item => item.ItemName)];

    private ReviewItemDraft Item(string example, string operation) =>
        Assert.Single(Generated().Draft.Items, item => item.Operation.Value == operation && item.ItemName == example);

    private ValueDraft? Traced(string example, string operation, string header) =>
        Item(example, operation).Values.SingleOrDefault(value => value.Path == "request.headers." + header);

    /// <summary>The header as the file sends it, its name compared without its case.</summary>
    private string? Header(string example, string operation, string header) =>
        Members(example, operation, "headers").Where(sent => string.Equals(sent.Key, header, StringComparison.OrdinalIgnoreCase)).Select(sent => sent.Value).SingleOrDefault();

    private Dictionary<string, string?> Members(string example, string operation, string place) =>
        Example(example, operation)["request"] is YamlMappingNode request && request.Children.TryGetValue(new YamlScalarNode(place), out var members)
            ? ((YamlMappingNode)members).Children.ToDictionary(member => ((YamlScalarNode)member.Key).Value!, member => ((YamlScalarNode)member.Value).Value)
            : [];

    private YamlNode Example(string example, string operation)
    {
        var stream = new YamlStream();
        stream.Load(new StringReader(Generated().Draft.Files.Single(file => file.Path.EndsWith(".examples.yaml", StringComparison.Ordinal)).Content));
        return stream.Documents[0].RootNode["operations"][operation][example];
    }
}
