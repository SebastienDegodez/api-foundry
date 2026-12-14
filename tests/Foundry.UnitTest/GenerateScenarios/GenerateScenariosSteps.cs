using Foundry.Application.TeamSpace;
using Foundry.Infrastructure.Design;
// Bindings of generate-scenarios.feature: Lina's team space with an in-memory team folder and no mapping (her scenarios link
// by their tags), the scenarios of a file read by an in-memory scenario reader (a file that is not Gherkin holds none, as the
// io.cucumber:gherkin reader answers), each attached file checked through the CheckScenarioFile query, then the generation
// through ProposeScenarioExamples, the entry point of the generation, with the accepted files (Claims API 0.9, unknown to
// an empty Microcks, is Lina's team's own), read in the proposal review (RetrieveProposal). Scenario names start with their
// number (S1_, S2_).
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.UnitTest.ContractAudits;
using Foundry.UnitTest.Design;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TeamSpace;
using Reqnroll;

namespace Foundry.UnitTest.GenerateScenarios;

[Binding]
public sealed class GenerateScenariosSteps
{
    private static readonly TeamSpaceId LinasTeam = new("claims-team");
    private static readonly ProposalId Proposal = new("generate-scenarios-1");
    private static readonly string[] Names = ["Consulter un sinistre", "Déclarer un sinistre", "Clore un sinistre"];
    private static readonly string[] ClaimsOperations = ["lire un sinistre", "déclarer un sinistre", "clore un sinistre"];

    private readonly InMemoryTeamFolder teamFolder = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly Dictionary<string, List<Scenario>> scenarios = [];
    private readonly OrderedDictionary<string, FeatureDocument> files = [];
    private readonly InMemoryProposalRepository proposals = new();
    private readonly CheckScenarioFileUseCase check;
    private readonly ProposeScenarioExamplesUseCase propose;

    private ScenarioFileSummary? summary;
    private ProposalReviewViewModel? review;
    private Action? attaching;

    public GenerateScenariosSteps()
    {
        var scenarioLinks = new ScenarioLinkSourcesReader(
            new TeamGherkinMappings(new TeamSpaceMappings(new NoMappings(), new NoTeamTrafficMappings())),
            new PreparedScenarios(scenarios));
        check = new CheckScenarioFileUseCase(contractReader, scenarioLinks);
        var microcks = new InMemorySources();
        propose = ScenarioExampleProposals.Of(
            new TeamGenerationSettings(new TeamSpaceSettings(teamFolder, new NoTeamAiChoices())),
            contractReader,
            scenarioLinks,
            new ApiDisplayNameWriter(),
            new ProposalSubmissions(new SubmitProposalUseCase(proposals)),
            new SeededDrawSource(),
            new OwnedApis(microcks, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(microcks)), contractReader));
    }

    [Given(@"^l'équipe de Lina a la graine (\d+)$")]
    public void LinasTeamHasTheSeed(string seed) => teamFolder.Configure(LinasTeam, seed);

    [Given(@"^Lina a choisi le contrat Claims API 0.9 avec « lire un sinistre », « déclarer un sinistre » et « clore un sinistre »$")]
    public void LinaChoseTheClaimsContract() =>
        contractReader.Prepare(ClaimsContracts.Document.Name, ClaimsContracts.Claims(ClaimsOperations));

    // S1_Lina joint claims.feature
    [Given(@"^le fichier « ([^»]+) » de Lina avec 3 scénarios, chacun tagué d'une opération du contrat$")]
    public void LinasFeatureWithThreeTaggedScenarios(string path)
    {
        scenarios[path] = [.. Enumerable.Range(0, 3).Select(rank => Scenario.Of(
            path,
            Names[rank],
            ["@operation:" + ClaimsContracts.Operation(ClaimsOperations[rank]).Value.Replace(' ', '_')],
            ["Lina " + Names[rank].ToLowerInvariant()],
            ScenarioRows.None()))];
        files[path] = new FeatureDocument(path, "Feature: Sinistres\n" + string.Join("\n", Names.Select(name => "  Scenario: " + name)));
    }

    [When(@"^Lina joint « ([^»]+) » à l'étape 2 puis génère$")]
    public async Task LinaAttachesTheFileThenGenerates(string path)
    {
        summary = Attached(path);
        await propose.HandleAsync(new GenerateExamplesFromScenariosCommand(Proposal.Value, LinasTeam, ClaimsContracts.Document, [files[path]]), TestContext.Current.CancellationToken);
        review = await new RetrieveProposalUseCase(proposals).HandleAsync(new RetrieveProposalQuery(Proposal, LinasTeam), TestContext.Current.CancellationToken);
    }

    [Then(@"^le fichier est accepté avec (\d+) scénarios reliés à (\d+) opérations$")]
    public void TheFileIsAccepted(int scenarioCount, int operationCount) =>
        Assert.Equal(new ScenarioFileSummary("features/claims.feature", scenarioCount, operationCount), summary);

    [Then(@"^la proposition contient (\d+) exemples d'origine « gherkin », chacun citant son scénario de « ([^»]+) »$")]
    public void TheProposalHoldsTheScenarioExamples(int count, string path)
    {
        var items = review!.Items.Where(item => item.Technique == "gherkin").ToList();
        Assert.Equal(count, items.Count);
        Assert.Equal(
            [path + "#consulter-un-sinistre", path + "#declarer-un-sinistre", path + "#clore-un-sinistre"],
            items.Select(item => item.Scenario?.Reference ?? string.Empty).ToList());
    }

    // S2_Lina joint un fichier qui n'est pas du Gherkin
    [Given(@"^le fichier « ([^»]+) » de Lina, qui n'est pas du Gherkin$")]
    public void LinasFileThatIsNotGherkin(string path) =>
        files[path] = new FeatureDocument(path, "openapi: 3.0.3\ninfo:\n  title: Claims API\n");

    [When(@"^Lina joint « ([^»]+) » à l'étape 2$")]
    public void LinaAttachesTheFile(string path) => attaching = () => Attached(path);

    [Then(@"^le fichier est refusé faute de scénario Gherkin lisible, le refus nommant « ([^»]+) »$")]
    public void TheFileIsRefused(string path)
    {
        var refusal = Assert.Throws<ScenarioFileWithoutScenarioException>(() => attaching!());
        Assert.Equal(path, refusal.Path);
    }

    private ScenarioFileSummary Attached(string path) =>
        check.Check(new CheckScenarioFileQuery(LinasTeam, ClaimsContracts.Document, files[path]));

    /// <summary>The team has no mapping.</summary>
    private sealed class NoMappings : ITeamMappingsGateway
    {
        public ValueTask<GherkinMappings> GherkinAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Gherkin(teamSpaceId));

        public GherkinMappings Gherkin(TeamSpaceId teamSpaceId) => GherkinMappings.None();
    }

    /// <summary>The scenarios of a file, none when the scenario gave none.</summary>
    private sealed class PreparedScenarios(Dictionary<string, List<Scenario>> scenarios) : IScenarioReaderGateway
    {

        public ValueTask<IReadOnlyList<Scenario>> ReadAsync(FeatureDocument feature, CancellationToken cancellationToken) => ValueTask.FromResult(Read(feature));
        public IReadOnlyList<Scenario> Read(FeatureDocument feature) => scenarios.GetValueOrDefault(feature.Path) ?? [];
    }

    /// <summary>The examples writer: answers the API's display name.</summary>
    private sealed class ApiDisplayNameWriter : IApiExamplesWriterGateway
    {

        public ValueTask<string> WriteAsync(ApiIdentity api, ExampleSet examples, CancellationToken cancellationToken) => ValueTask.FromResult(Write(api, examples));
        public string Write(ApiIdentity api, ExampleSet examples) => api.DisplayName();
    }
}
