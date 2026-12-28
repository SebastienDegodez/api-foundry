// Bindings of algorithm-catalogue.feature: the catalogue the core declares, a company algorithm, and the configuration of
// each team space (read by the real adapter in the infrastructure, a double here), entering through
// ListAlgorithmsUseCase. Scenario names start with their number (S1_…S5_).
using System.Globalization;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Design;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.TeamSpace;
using Reqnroll;
using static Foundry.Application.Design.AlgorithmListViewModel;
using Foundry.Application.TeamSpace;

namespace Foundry.UnitTest.AlgorithmCatalogue;

[Binding]
public sealed class AlgorithmCatalogueSteps
{
    private static readonly Dictionary<AlgorithmState, string> States = new()
    {
        [AlgorithmState.On] = "activé",
        [AlgorithmState.Off] = "désactivé",
        [AlgorithmState.AlwaysOn] = "toujours actif",
    };

    private static readonly Dictionary<IgnoredReason, string> Reasons = new()
    {
        [IgnoredReason.Unknown] = "inconnu",
        [IgnoredReason.AlwaysOn] = "toujours actif",
    };

    private readonly InMemoryTeamFolder teamFolder = new();
    private readonly List<DeclaredAlgorithm> declared =
    [
        new(new BoundaryValuesV1(), new AlgorithmSource("core")),
        new(new EquivalencePartitionsV1(), new AlgorithmSource("core")),
    ];

    private AlgorithmListViewModel? listed;

    [Given(@"^l'espace « (.*)» sans algorithme désactivé$")]
    public void ATeamSpaceThatSwitchedNothingOff(string teamSpace) => teamFolder.SwitchOff(new TeamSpaceId(teamSpace.Trim()));

    [Given(@"^l'espace « ([^»]+) » dont .foundry/config.yaml désactive « ([^»]+) »$")]
    public void ATeamSpaceThatSwitchedOff(string teamSpace, string algorithm) =>
        teamFolder.SwitchOff(new TeamSpaceId(teamSpace), algorithm);

    [Given(@"^l'espace « ([^»]+) » dont .foundry/config.yaml désactive « ([^»]+) » et « ([^»]+) »$")]
    public void ATeamSpaceThatSwitchedTwoOff(string teamSpace, string first, string second) =>
        teamFolder.SwitchOff(new TeamSpaceId(teamSpace), first, second);

    [Given(@"^l'entreprise ajoute l'algorithme « ([^ ]+) v(\d+) »$")]
    public void ACompanyAddsAnAlgorithm(string id, int version) =>
        declared.Add(new DeclaredAlgorithm(new CompanyAlgorithm(new AlgorithmReference(id, version)), new AlgorithmSource("com.acme.Numbers")));

    [When(@"^Karim ouvre Contexte dans « (.*)»$")]
    public async Task KarimOpensContext(string teamSpace) =>
        listed = await new ListAlgorithmsUseCase(AlgorithmCatalog.Of(declared), new TeamDisabledAlgorithms(new TeamSpaceSettings(teamFolder, new NoTeamAiChoices())), Contributor.OfTheTeam)
            .HandleAsync(new ListAlgorithmsQuery(new TeamSpaceId(teamSpace.Trim())), TestContext.Current.CancellationToken);

    [Then(@"la zone des algorithmes liste :")]
    public void TheAlgorithmZoneLists(Table expected)
    {
        var rows = expected.Rows.Select(row => new[] { row[0].Trim(), row[1].Trim(), row[2].Trim() }.AsEnumerable().ToList()).ToList();
        Assert.Equal(
            rows,
            listed!.Algorithms.Select(row => new[] { row.Algorithm, row.Version.ToString(CultureInfo.InvariantCulture), States[row.State] }.ToList()).ToList());
    }

    [Then(@"^l'algorithme « ([^»]+) » est « ([^»]+) »$")]
    public void AnAlgorithmIs(string algorithm, string state) =>
        Assert.Equal(state, States[listed!.Algorithms.First(row => row.Algorithm == algorithm).State]);

    [Then(@"^le dernier algorithme listé est « ([^»]+) » en version (\d+)$")]
    public void TheLastAlgorithm(string algorithm, int version)
    {
        var last = listed!.Algorithms[^1];
        Assert.Equal((algorithm, version), (last.Algorithm, last.Version));
    }

    [Then(@"aucun nom de disabledAlgorithms n'est signalé")]
    public void NothingIsReported() => Assert.Empty(listed!.Ignored);

    [Then(@"les noms signalés sont :")]
    public void TheNamesReported(Table expected) =>
        Assert.Equal(
            expected.Rows.Select(row => (row[0].Trim(), row[1].Trim())).ToList(),
            listed!.Ignored.Select(name => (name.Name, Reasons[name.Reason])).ToList());

    /// <summary>An algorithm a company declares: it designs no value.</summary>
    private sealed record CompanyAlgorithm(AlgorithmReference Reference) : IDesignAlgorithm
    {
        public IReadOnlyList<DesignedValue> Values(SchemaSpecification field) => [];
    }
}
