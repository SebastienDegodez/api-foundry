using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.TeamSpace;
// Bindings of catalogue-traffic-divergences.feature: the dated contract / traffic divergences on each card of the
// catalogue and the state filter « avec écarts », at the use-case level (EP-001-S10, FR-101, FR-102, NFR-02, NFR-03). A
// pass of the projection (ProjectCatalogueUseCase) reads, through the port of the catalogue and the adapter that asks Test
// design (IDesignApiDivergenceCounts, its implementation ApiDivergenceCountsOfDesign), the counts every replica kept by hour and the divergence decisions of each team
// space; a person reads the catalogue (ReadCatalogueUseCase) under the filter they chose. By the test placement rules of
// the repository (AGENTS.md: Foundry.UnitTest runs no container), Microcks, the bindings and the store of the catalogue
// are the in-memory doubles of CatalogueSources, the counts of the replicas the in-memory shared volume of the traffic
// counts (SharedCountsVolume) and the decisions the in-memory journal DecidedDivergences; the file adapters are proven by
// their own tests and the host test of the walking skeleton. Each count is kept as the counting pass of a replica writes
// it: names and numbers only. The pass and the reading run at one fixed clock; the hours are UTC.
using Foundry.UnitTest.NominalExamples;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.Contract;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Design;
using Foundry.UnitTest.TrafficCounts;
using Reqnroll;

namespace Foundry.UnitTest.Catalogue;

[Binding]
[Scope(Tag = "catalogue-traffic-divergences")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed partial class CatalogueTrafficDivergencesSteps
{
    private const string Common = "API commune";
    private const string NotObserved = "pas de trafic observé";

    /// <summary>The hour of reception of the counts the scenarios give, in UTC; the pass reads them that long after it.</summary>
    private static readonly DateTimeOffset LastHour = new(2026, 12, 9, 8, 0, 0, TimeSpan.Zero);

    private static readonly OperationKey Orders = new("POST /orders");

    /// <summary>Breaking divergences of the counts, each of its own place and rule, in the order the scenarios count them.</summary>
    private static readonly DivergenceKey[] Breaking =
    [
        Key("request", DivergenceLocation.Body, ["amount"], DivergenceRule.ValueOutsideBounds),
        Key("request", DivergenceLocation.Body, ["quantity"], DivergenceRule.ValueOutsideType),
    ];

    /// <summary>Non-breaking divergences of the counts, each of a rule of its own, in the order the scenarios count them.</summary>
    private static readonly DivergenceKey[] NonBreaking =
    [
        Key("request", DivergenceLocation.Body, ["note"], DivergenceRule.FieldNotDeclared),
        Key("201", DivergenceLocation.Header, ["x-channel"], DivergenceRule.HeaderNotDeclared),
        Key("409", DivergenceLocation.Status, [], DivergenceRule.StatusNotDeclared),
    ];

    private readonly CatalogueSources sources = new();
    private readonly SharedCountsVolume volume = new();
    private readonly DecidedDivergences journal = new();
    private readonly InstanceClock clock = new();
    private readonly ProjectCatalogueUseCase project;
    private readonly ReadCatalogueUseCase read;
    private readonly Dictionary<string, (ApiIdentity Api, TeamSpaceId CountedBy)> imported = new(StringComparer.Ordinal);
    private readonly List<string> observedValues = [];
    private DateTimeOffset moment = LastHour + TimeSpan.FromHours(2);
    private ContractState? state;
    private CatalogueViewModel? opened;

    public CatalogueTrafficDivergencesSteps()
    {
        var threshold = new StalenessThreshold(TimeSpan.FromDays(7));
        var shapes = new YamlContractShapes();
        project = new ProjectCatalogueUseCase(
            new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader()),
            new RestApiIndicators(
                new ContractGovernanceAudits(new ImportedContractAudits(
                    new DesignImportedContractTexts(new ImportedContractTextsOfDesign(sources)), new YamlContractOutlines(),
                        new TeamAuditRuleChoices(new TeamSpaceAuditRules(sources)))),
                new ProposedVersionSourcesReader(
                    sources,
                    new ContractGovernanceVersions(new ContractIdentities(shapes)),
                    new TestDesignImportedContracts(new RetrieveImportedContractUseCase(sources)),
                    new ContractGovernanceCompatibility(new ContractCompatibilities(shapes))),
                new TestDesignTrafficDivergences(new ApiDivergenceCountsOfDesign(volume, journal, DivergenceDecisionsBound.Default), threshold)),
            sources,
            clock,
            NoProposedApis.Instance);
        read = new ReadCatalogueUseCase(sources, threshold, clock);
    }

    [Given(@"^(\S+) v(\S+), (?:de |d')(\S+), importée dans Microcks$")]
    public void AnApiOfATeamImported(string name, string version, string team) => ImportOf(name, version, team);

    [Given(@"^(\S+) v(\S+), API commune, importée dans Microcks$")]
    public void ACommonApiImported(string name, string version) => ImportOf(name, version, Common);

    [Given(@"^les comptes de trafic de recette d'(\S+) des 7 derniers jours ne montrent aucun écart avec le contrat, la dernière tranche d'une heure lue par la passe du catalogue datant de (\d+) heures$")]
    public void TheCountsShowNoDivergence(string name, int hours)
    {
        moment = LastHour + TimeSpan.FromHours(hours);
        Count(name, LastHour, 0, 0);
    }

    [Given(@"^les comptes de trafic de recette d'(\S+) des 7 derniers jours montrent (\d+) écarts? cassants? et (\d+) non cassants(?: avec le contrat, aucun accepté)?, la dernière tranche d'une heure lue datant de (\d+) minutes$")]
    public void TheCountsShowDivergences(string name, int breaking, int nonBreaking, int minutes)
    {
        moment = LastHour + TimeSpan.FromMinutes(minutes);
        Count(name, LastHour, breaking, nonBreaking);
    }

    /// <summary>The values a call carried: the counting keeps names and numbers only, so they reach no count.</summary>
    [Given(@"^un appel de recette d'(\S+) portait orderId (\S+) et amount (\d+)$")]
    public void ACallCarried(string name, string orderId, string amount) => observedValues.AddRange([orderId, amount]);

    [Given(@"^aucun appel de recette d'(\S+) n'a été compté dans les 7 derniers jours$")]
    public void NoCallCounted(string name) => Assert.True(imported.ContainsKey(name), name + " is imported, with no count");

    [Given(@"^les seuls appels de recette d'(\S+) comptés datent de 8 jours, avec (\d+) écarts non cassants$")]
    public void TheOnlyCallsAreEightDaysOld(string name, int nonBreaking) => Count(name, moment - TimeSpan.FromDays(8), 0, nonBreaking);

    [Given(@"^(\S+) a accepté l'un des écarts non cassants d'(\S+) en ignorant sa règle pour \S+$")]
    public void TheTeamAcceptedOneDivergence(string team, string name) => Accept(team, name, NonBreaking[0]);

    [Given(@"^le catalogue (?:d'|de )(.+), affiché sous « Toutes »$")]
    public void TheCatalogueHolds(string apis) => Catalogue(apis);

    [Given(@"^le catalogue (?:d'|de )(.+), et le filtre « avec écarts » choisi sous « Toutes »$")]
    public async Task TheCatalogueHoldsUnderTheStateFilter(string apis)
    {
        Catalogue(apis);
        state = ContractState.WithDivergences;
        opened = (await Read(CatalogueScope.All));
    }

    [When(@"^Karim ouvre le catalogue$")]
    [When(@"^Karim, de \S+, ouvre le catalogue$")]
    public async Task KarimOpensTheCatalogue()
    {
        opened = (await Read(CatalogueScope.All));
    }

    [When(@"^Karim choisit le filtre d'état « avec écarts »(?: sous « Toutes »)?$")]
    public async Task KarimChoosesTheStateFilter()
    {
        state = ContractState.WithDivergences;
        opened = (await Read(CatalogueScope.All));
    }

    [When(@"^Karim passe sous « Communes »$")]
    public async Task KarimMovesToCommon()
    {
        opened = (await Read(CatalogueScope.Common));
    }

    /// <summary>
    /// What the card writes, read back as the counts and the age it is written from: « pas de trafic observé », none of
    /// them; « 0 écart contrat / trafic », no divergence; otherwise the breaking, the non-breaking and the accepted ones.
    /// </summary>
    [Then(@"^la carte d'(\S+) affiche « ([^»]+) »$")]
    public void TheCardShows(string name, string text) => Assert.Equal(Shown(text), Card(name).Divergences);

    [Then(@"^aucune carte n'affiche « conforme » ni un score de conformité$")]
    public void NoCardShowsAVerdict()
    {
        Assert.NotEmpty(Opened().Apis);
        Assert.All(Opened().Apis, api => Assert.NotNull(api.Divergences.CheckedAt));
        var answer = Texts(JsonSerializer.SerializeToNode(Opened()));
        Assert.DoesNotContain(answer, text => text.Contains("conform", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(answer, text => text.Contains("score", StringComparison.OrdinalIgnoreCase));
    }

    [Then(@"^ni (\S+) ni (\d+) n'apparaissent dans ce que le catalogue montre et envoie à Karim$")]
    public void NoValueReachesKarim(string orderId, string amount)
    {
        Assert.Equal([orderId, amount], observedValues);
        Assert.All(Opened().Apis, api => Assert.NotNull(api.Divergences.CheckedAt));
        var answer = Texts(JsonSerializer.SerializeToNode(Opened()));
        Assert.DoesNotContain(answer, text => text.Contains(orderId, StringComparison.Ordinal));
        Assert.DoesNotContain(answer, text => text == amount);
    }

    [Then(@"^la carte d'(\S+) n'affiche pas « 0 écart »$")]
    public void TheCardShowsNoZero(string name)
    {
        var divergences = Card(name).Divergences;
        Assert.Equal<(int?, int?, int?)>((null, null, null), (divergences.Breaking, divergences.NonBreaking, divergences.Accepted));
    }

    [Then(@"^seule (\S+) est listée$")]
    public void OnlyThisApiIsListed(string name) => Assert.Equal([name], Opened().Apis.Select(api => api.Api.Name.Value));

    [Then(@"^aucune API n'est listée$")]
    public void NoApiIsListed() => Assert.Empty(Opened().Apis);

    /// <summary>
    /// The APIs of a catalogue as a Given lists them, « acme-orders (orders-team, 4 écarts, aucun accepté) »: their owner,
    /// then their counts in the last hour: no traffic, no divergence, or one breaking and the others non-breaking, each
    /// accepted by a decision of their team when the Given says so.
    /// </summary>
    private void Catalogue(string apis)
    {
        foreach (Match api in ListedApi().Matches(apis))
        {
            var name = api.Groups["name"].Value;
            ImportOf(name, "1.0.0", api.Groups["owner"].Value);
            CountAsListed(name, api.Groups["counts"].Value);
        }
    }

    private void CountAsListed(string name, string counts)
    {
        if (counts == "pas de trafic")
        {
            return;
        }

        var divergences = int.Parse(Regex.Match(counts, @"^\d+").Value, System.Globalization.CultureInfo.InvariantCulture);
        var nonBreakingOnly = counts.Contains("non cassants", StringComparison.Ordinal);
        var breaking = nonBreakingOnly || divergences == 0 ? 0 : 1;
        Count(name, LastHour, breaking, divergences - breaking);
        if (Regex.Match(counts, @"tous deux acceptés par (\S+)$") is { Success: true } accepted)
        {
            Accept(accepted.Groups[1].Value, name, NonBreaking[0]);
            Accept(accepted.Groups[1].Value, name, NonBreaking[1]);
        }
    }

    private void ImportOf(string name, string version, string owner)
    {
        var api = ApiIdentity.Of(name, version);
        if (owner == Common)
        {
            sources.ImportApi(new ImportedApi(api, [new RepositoryName(Forge.GitHub, "acme/" + name)], []));
            imported[name] = (api, new TeamSpaceId("payments-team"));
            return;
        }

        sources.Bind(new TeamBinding(new TeamSpaceId(owner), new RepositoryScope(Forge.GitHub, owner + "/" + name)));
        sources.ImportApi(new ImportedApi(api, [new RepositoryName(Forge.GitHub, owner + "/" + name)], []));
        imported[name] = (api, new TeamSpaceId(owner));
    }

    /// <summary>The counts one replica of the team space kept for the API in that hour: its calls and its divergences.</summary>
    private void Count(string name, DateTimeOffset hour, int breaking, int nonBreaking)
    {
        var (api, team) = imported[name];
        IEnumerable<DivergenceKey> divergences = [.. Breaking.Take(breaking), .. NonBreaking.Take(nonBreaking)];
        volume.Save(ReplicaTrafficCounts.Recall(team, new ReplicaId("replica-" + name), new CountedReceptions(
            new CountedPeriod(new CountingSince(hour), hour + TimeSpan.FromMinutes(10)),
            HourlyCounts.Of([KeyValuePair.Create(new ApiHour(api, CountedHour.Of(hour)), ApiTrafficCounts.Of(
            [
                KeyValuePair.Create<ICountedTraffic, CallCount>(new CountedOperation(Orders), new CallCount(1240)),
                .. divergences.Select(divergence => KeyValuePair.Create<ICountedTraffic, CallCount>(new CountedDivergence(Orders, divergence), new CallCount(3))),
            ]))]))));
    }

    /// <summary>A person of the team ignores the rule of that divergence for the API (E2.6): the team accepts it.</summary>
    private void Accept(string team, string name, DivergenceKey divergence)
    {
        var subject = new DivergenceSubject(imported[name].Api, new DivergencePoint(Orders, divergence));
        journal.Record(
            new TeamSpaceId(team),
            new DivergenceDecided(new DivergenceVerdict(subject, DivergenceChoice.RuleIgnored), new DivergenceStamp(new Decider("ines"), LastHour)),
            DivergenceDecisionsBound.Standard,
            _ => true);
    }

    /// <summary>A pass of the projection at the moment the Givens set, then the reading at that same moment.</summary>
    private async Task<CatalogueViewModel> Read(CatalogueScope scope)
    {
        clock.Now = moment;
        await project.HandleAsync(new ProjectCatalogueCommand(), TestContext.Current.CancellationToken);
        return (await read.HandleAsync(new ReadCatalogueQuery(new CatalogueFilter(scope, null), state), TestContext.Current.CancellationToken));
    }

    private CatalogueViewModel Opened() => opened ?? throw new InvalidOperationException("the catalogue has not been opened");

    private CatalogueApiViewModel Card(string name) => Assert.Single(Opened().Apis, api => api.Api.Name.Value == name);

    private CatalogueDivergencesViewModel Shown(string text)
    {
        if (text == NotObserved)
        {
            return CatalogueDivergencesViewModel.NotObserved;
        }

        var shown = CardText().Match(text);
        Assert.True(shown.Success, "a text of the divergences of a card: " + text);
        var age = Age(shown.Groups["age"].Value);
        return new CatalogueDivergencesViewModel(
            Number(shown.Groups["breaking"]), Number(shown.Groups["nonBreaking"]), Number(shown.Groups["accepted"]), moment - age, age);
    }

    private static int Number(Group group) => group.Success ? int.Parse(group.Value, System.Globalization.CultureInfo.InvariantCulture) : 0;

    /// <summary>« 2 h », « 40 min »: the age the card shows, read back as a duration.</summary>
    private static TimeSpan Age(string shown) => shown.EndsWith(" h", StringComparison.Ordinal)
        ? TimeSpan.FromHours(int.Parse(shown[..^2], System.Globalization.CultureInfo.InvariantCulture))
        : TimeSpan.FromMinutes(int.Parse(shown[..^4], System.Globalization.CultureInfo.InvariantCulture));

    private static DivergenceKey Key(string part, DivergenceLocation location, string[] path, DivergenceRule rule) =>
        new(new DivergencePlace(part, new DivergenceField(location, new FieldPath([.. path]))), rule);

    /// <summary>Every name and every text or number a JSON document holds.</summary>
    private static List<string> Texts(JsonNode? node) => node switch
    {
        JsonObject fields => [.. fields.SelectMany(field => (List<string>)[field.Key, .. Texts(field.Value)])],
        JsonArray items => [.. items.SelectMany(Texts)],
        JsonValue value => [value.ToJsonString().Trim('"')],
        _ => [],
    };

    [GeneratedRegex(@"^(?:0 écart contrat / trafic|(?<breaking>\d+) écarts? cassants? · (?<nonBreaking>\d+) non cassants?(?:, dont (?<accepted>\d+) acceptés?)?) · vérifié il y a (?<age>\d+ (?:h|min))$")]
    private static partial Regex CardText();

    [GeneratedRegex(@"(?<name>[a-z-]+) \((?<owner>[^,]+), (?<counts>[^)]+)\)")]
    private static partial Regex ListedApi();
}
