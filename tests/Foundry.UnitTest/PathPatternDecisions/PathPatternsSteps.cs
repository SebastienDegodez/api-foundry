using Foundry.UnitTest.TeamSpace;
using Foundry.Application.TeamSpace;
using Foundry.Application.Traffic;
using Foundry.Infrastructure.Design;
// Bindings of path-patterns.feature: the scenarios enter through Test design's ListPathPatternsUseCase,
// ConfirmPathPatternUseCase and CorrectPathPatternUseCase, and read the candidates through TrafficCandidates, wired
// to Traffic observation's ListObservedExchangesUseCase, ITeamContractSources and Team context's
// ITeamSpaceSettings as the composition root wires them; every gateway is an in-memory double.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.RegularExpressions;
using Foundry.Application.Design;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;
using Foundry.UnitTest.NominalExamples;
using Foundry.UnitTest.TrafficReception;
using Reqnroll;

namespace Foundry.UnitTest.PathPatternDecisions;

[Binding]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed partial class PathPatternsSteps
{
    private static readonly TeamSpaceId PaymentsTeam = new("payments-team");
    private static readonly Decider Karim = new("karim");
    private static readonly ApiIdentity OrderApi = ApiIdentity.Of("Order API", "1.3");

    private readonly InMemoryObservedTraffic traffic = new();
    private readonly InMemoryContracts contracts = new();
    private readonly InMemoryContractReader contractReader = new();
    private readonly InMemoryPathDecisions decisions = new();
    private readonly ListPathPatternsUseCase listPathPatterns;
    private readonly ConfirmPathPatternUseCase confirmPathPattern;
    private readonly CorrectPathPatternUseCase correctPathPattern;
    private readonly ListTrafficCandidatesUseCase listTrafficCandidates;

    private Exception? refusal;

    public PathPatternsSteps()
    {
        var observedExchanges = new ObservedTrafficExchanges(new TrafficObservations(traffic, traffic, traffic));
        var teamContracts = new TeamContractSourcesReader(
            new OwnedApis(contracts, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(contracts)), new InMemoryContractReader()),
            contracts,
            new TeamDeclaredContractFiles(new TeamSpaceContracts(contracts)),
            contracts,
            contracts,
            contracts);
        var sources = new PathPatternSourceReader(
            teamContracts, contractReader, observedExchanges, new TeamDictionaryFiles(new TeamSpaceSettings(decisions, new NoTeamAiChoices())));
        listPathPatterns = new ListPathPatternsUseCase(sources, decisions);
        confirmPathPattern = new ConfirmPathPatternUseCase(sources, decisions, decisions);
        correctPathPattern = new CorrectPathPatternUseCase(sources, decisions, decisions);
        listTrafficCandidates = new ListTrafficCandidatesUseCase(new TrafficDesignSourceReader(
            teamContracts,
            contractReader,
            contracts,
            new TeamTrafficMappings(new TeamSpaceMappings(new NoTeamMappings(), new NoTrafficMappings())),
            observedExchanges,
            decisions));
    }

    [Given(@"^Order API 1\.3, avec « GET /orders/\{orderId\} », importée dans Microcks$")]
    public void OrderApiWithOrderIdInMicrocks()
    {
        var order = new ContractDocument("Order API-1.3.yaml", "contrat Order API 1.3 de Microcks");
        contracts.ImportApi(OrderApi, order);
        contractReader.Prepare(order.Name, ContractMother.RestContract("Order API 1.3", [new OperationKey("GET /orders/{orderId}")]));
    }

    [Given(@"^le dictionnaire « (\S+) » de payments-team, pour le champ (\S+), avec « (\S+) »$")]
    public void ADictionaryOfPaymentsTeam(string name, string field, string value) =>
        decisions.AddDictionary(PaymentsTeam, new TeamDictionary(new DictionaryName(name), field, [value]));

    [Given(@"^payments-team a reçu les appels « (\S+) (\S+) » et « (\S+) (\S+) »$")]
    public void PaymentsTeamReceivedTwoCalls(string firstMethod, string firstPath, string secondMethod, string secondPath) =>
        traffic.Receive(PaymentsTeam, [firstMethod + " " + firstPath, secondMethod + " " + secondPath]);

    [When(@"^payments-team reçoit ensuite (\d+) appels « (\S+) (\S+) »$")]
    public void PaymentsTeamThenReceives(int count, string method, string path) =>
        traffic.Receive(PaymentsTeam, Enumerable.Repeat(method + " " + path, count));

    [When(@"^Karim ouvre les motifs proposés$")]
    public void KarimOpensTheProposedPatterns() => Patterns();

    [When(@"^Karim confirme le motif « (\S+) »$")]
    public void KarimConfirms(string pattern) =>
        confirmPathPattern.Handle(new ConfirmPathPatternCommand(PaymentsTeam, new PathPatternId(pattern), Karim));

    [When(@"^Karim corrige le motif « (\S+) » en « (\S+) »$")]
    public void KarimCorrects(string pattern, string corrected) =>
        correctPathPattern.Handle(new CorrectPathPatternCommand(PaymentsTeam, new PathPatternId(pattern), corrected, Karim));

    [Given(@"^le journal des motifs de payments-team garde déjà (\d+) décisions$")]
    public void TheJournalAlreadyKeeps(int count)
    {
        var elsewhere = new PathPatternDecided(
            new PathConfirmation(PathPattern.Parse("/elsewhere/{elsewhereId}", NamingOrigin.Person())),
            new PathDecisionStamp(Karim, DateTimeOffset.Parse("2026-12-01T09:00:00Z", CultureInfo.InvariantCulture)));
        foreach (var decided in Enumerable.Repeat(elsewhere, count))
        {
            decisions.Record(PaymentsTeam, decided);
        }
    }

    [Given(@"^payments-team a reçu des appels sur (\d+) chemins de forme différente$")]
    public void PaymentsTeamReceivedDistinctShapes(int count) =>
        traffic.Receive(PaymentsTeam, Enumerable.Range(0, count).Select(number => "GET /" + Letters(number)));

    [When(@"^Karim tente de confirmer le motif « (\S+) »$")]
    public void KarimTriesToConfirm(string pattern) => Refused(() => KarimConfirms(pattern));

    [When(@"^Karim tente de corriger le motif « (\S+) » en « (\S+) »$")]
    public void KarimTriesToCorrect(string pattern, string corrected) => Refused(() => KarimCorrects(pattern, corrected));

    [Then(@"^le journal des motifs compte (\d+) décisions?$")]
    public void TheJournalCounts(int count) => Assert.Equal(count, Patterns().Decisions.Count);

    [Then(@"^(\d+) motifs sont listés et (\d+) autres sont comptés$")]
    public void PatternsListedAndCounted(int listed, int hidden)
    {
        var list = Patterns();
        Assert.Equal([listed, hidden], new[] { list.Patterns.Count, list.Hidden });
    }

    [Then(@"^le motif « (\S+) » est proposé à confirmer, pour (\d+) appels?$")]
    [Given(@"^le motif « (\S+) » est proposé à confirmer, pour (\d+) appels?$")]
    public void ThePatternIsProposed(string pattern, int calls) => AssertPattern(pattern, PatternStatus.Proposed, calls);

    [Then(@"^le motif « (\S+) » est confirmé, pour (\d+) appels?$")]
    public void ThePatternIsConfirmed(string pattern, int calls) => AssertPattern(pattern, PatternStatus.Confirmed, calls);

    [Then(@"^le motif « (\S+) » est corrigé, pour (\d+) appels?$")]
    public void ThePatternIsCorrected(string pattern, int calls) => AssertPattern(pattern, PatternStatus.Corrected, calls);

    [Then(@"^le paramètre (\S+) de « (\S+) » vient du contrat « ([^»]+) »$")]
    public void TheParameterComesFromTheContract(string name, string pattern, string api) =>
        AssertOrigin(name, pattern, NamingSource.Contract, api.Trim());

    [Then(@"^le paramètre (\S+) de « (\S+) » vient du segment précédent « (\S+) »$")]
    public void TheParameterComesFromThePreviousSegment(string name, string pattern, string segment) =>
        AssertOrigin(name, pattern, NamingSource.PreviousSegment, segment);

    [Then(@"^le paramètre (\S+) de « (\S+) » vient du dictionnaire « (\S+) »$")]
    public void TheParameterComesFromTheDictionary(string name, string pattern, string dictionary) =>
        AssertOrigin(name, pattern, NamingSource.Dictionary, dictionary);

    [Then(@"^les motifs citent l'algorithme « ([^»]+) »$")]
    public void ThePatternsCiteTheAlgorithm(string algorithm) => Assert.Equal(algorithm.Trim(), Patterns().Algorithm.Text());

    [Then(@"^aucun motif ne porte de nom générique$")]
    public void NoPatternHasAGenericName()
    {
        IReadOnlyList<string> texts = [.. Patterns().Patterns.Select(found => found.Pattern.Text())];
        Assert.DoesNotContain(texts, text => Generic().IsMatch(text));
        Assert.All(texts, text => Assert.Contains('{', text));
    }

    [Then(@"^le journal des motifs trace la correction de « (\S+) » en « (\S+) » par Karim$")]
    public void TheJournalTracesTheCorrection(string pattern, string corrected)
    {
        var latest = Patterns().Decisions[0];
        var correction = Assert.IsType<PathCorrection>(latest.Decision);
        Assert.Equal([pattern, corrected], new[] { correction.Proposed.Text(), correction.Corrected.Text() });
        Assert.Equal(Karim, latest.Stamp.Decider);
    }

    [Then(@"^le journal des motifs trace la confirmation de « (\S+) » puis sa correction, la plus récente en premier$")]
    public void TheJournalTracesTheConfirmationThenTheCorrection(string pattern)
    {
        var journal = Patterns().Decisions;
        Assert.Equal(2, journal.Count);
        Assert.Equal(pattern, Assert.IsType<PathCorrection>(journal[0].Decision).Proposed.Text());
        Assert.Equal(pattern, Assert.IsType<PathConfirmation>(journal[1].Decision).Pattern.Text());
        Assert.True(journal[0].Stamp.DecidedAt > journal[1].Stamp.DecidedAt);
    }

    [Then(@"^les candidats d'Order API 1\.3 ne viennent que de « (\S+) »$")]
    public void TheCandidatesOfOrderApiComeOnlyFrom(string path)
    {
        var values = new List<string>();
        foreach (var example in listTrafficCandidates.List(PaymentsTeam).Apis.Where(api => api.Api.Equals(OrderApi)).SelectMany(api => api.Examples().Stream()))
        {
            example.Exchange().Request.Parameters.ForEach((_, value) => values.Add(value.Json));
        }
        Assert.Equal(["\"" + path[(path.LastIndexOf('/') + 1)..] + "\""], values);
    }

    [Then(@"^la décision est refusée : (\S+)$")]
    public void TheDecisionIsRefused(string reason) => Assert.Equal(reason, refusal?.Message ?? "accepted");

    [Then(@"^le journal des motifs est vide$")]
    public void TheJournalIsEmpty() => Assert.Empty(Patterns().Decisions);

    /// <summary>A word without digit for each number, so that every path is fixed: <c>shape-bc</c> for 12.</summary>
    private static string Letters(int number) =>
        "shape-" + string.Concat(number.ToString(CultureInfo.InvariantCulture).Select(digit => (char)('a' + digit - '0')));

    [GeneratedRegex(@"\{(param|parameter|arg|argument|var|variable|p)\d*\}", RegexOptions.IgnoreCase)]
    private static partial Regex Generic();

    private void Refused(Action decision)
    {
        try
        {
            decision();
        }
        catch (Exception refused) when (refused is not OutOfMemoryException)
        {
            refusal = refused;
        }
    }

    private PathPatternListViewModel Patterns() => listPathPatterns.List(PaymentsTeam);

    private ObservedPathPattern Pattern(string text)
    {
        var patterns = Patterns().Patterns;
        var found = patterns.Where(candidate => candidate.Pattern.Text() == text).ToList();
        Assert.True(found.Count == 1, text + " among " + string.Join(", ", patterns.Select(pattern => pattern.Pattern.Text())));
        return found[0];
    }

    private void AssertPattern(string text, PatternStatus status, int calls)
    {
        var found = Pattern(text);
        Assert.Equal((status, calls), (found.Status, found.Calls));
    }

    private void AssertOrigin(string name, string text, NamingSource source, string detail)
    {
        var named = Pattern(text).Pattern.NamedSegments().First(segment => segment.Name.Value == name);
        Assert.Equal((source, detail), (named.Origin.Source, named.Origin.Detail));
    }

    /// <summary>A team without <c>.foundry/mappings.yaml</c>: every flow is bound by its service name or a label, or unmatched.</summary>
    private sealed class NoTrafficMappings : ITeamTrafficMappingsGateway
    {
        public ValueTask<TrafficMappings> TrafficAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Traffic(teamSpaceId));

        public TrafficMappings Traffic(TeamSpaceId teamSpaceId) => new([]);
    }
}
