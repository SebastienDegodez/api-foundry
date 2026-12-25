// Bindings of catalogue-recent-divergences.feature: the divergences no team accepted in the « Changements récents » panel,
// at the use-case level (EP-001-S21, FR-102). A pass of the projection (ProjectCatalogueUseCase) reads, through the adapter
// that asks Test design (IDesignApiDivergenceCounts, its implementation ApiDivergenceCountsOfDesign), the counts every
// replica kept by hour and the divergence decisions of each team space; a person reads the catalogue
// (ReadCatalogueUseCase) at the moment the scenario gives. The doubles are those of catalogue-traffic-divergences.feature:
// the in-memory sources, the in-memory shared volume of the traffic counts and the in-memory journal of the decisions.
using Foundry.UnitTest.ApiAssignments;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.TeamSpace;
using Foundry.UnitTest.NominalExamples;
using System.Diagnostics.CodeAnalysis;
using Foundry.Application.Catalogue;
using Foundry.Application.Design;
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
using Foundry.UnitTest.Authorization;

namespace Foundry.UnitTest.Catalogue;

[Binding]
[Scope(Tag = "catalogue-recent-divergences")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class CatalogueRecentDivergencesSteps
{
    /// <summary>The value of status out of its enum in the answer 200: the divergence the scenarios show first.</summary>
    private static readonly DivergenceKey StatusOutsideEnum =
        new(new DivergencePlace("200", new DivergenceField(DivergenceLocation.Body, new FieldPath(["status"]))), DivergenceRule.ValueOutsideEnum);

    private readonly CatalogueSources sources = new();
    private readonly SharedCountsVolume volume = new();
    private readonly DecidedDivergences journal = new();
    private readonly InstanceClock clock = new();
    private readonly ProjectCatalogueUseCase project;
    private readonly ReadCatalogueUseCase read;
    private readonly Dictionary<string, (ApiIdentity Api, TeamSpaceId CountedBy)> imported = new(StringComparer.Ordinal);
    private OperationKey shownOn = new("GET /orders/{id}");
    private CatalogueViewModel? opened;

    public CatalogueRecentDivergencesSteps()
    {
        var threshold = new StalenessThreshold(TimeSpan.FromDays(7));
        var shapes = new YamlContractShapes();
        project = new ProjectCatalogueUseCase(
            new DesignServedApiOwnerships(new OwnedApisOfDesign(new OwnedApis(sources, new TeamRepositoryOwners(new TeamSpaceRepositoryOwners(sources)), new InMemoryContractReader(), Assigned.Nothing))),
            new ProposedVersionSourcesReader(
                sources,
                new ContractGovernanceVersions(new ContractIdentities(shapes)),
                new TestDesignImportedContracts(new ImportedContractTextsOfDesign(sources)),
                new ContractGovernanceCompatibility(new ContractCompatibilities(shapes)),
                new ContractGovernanceAudits(new ImportedContractAudits(
                    new DesignImportedContractTexts(new ImportedContractTextsOfDesign(sources)), new YamlContractOutlines(),
                        new TeamAuditRuleChoices(new TeamSpaceAuditRules(sources)))),
                new TestDesignTrafficDivergences(new ApiDivergenceCountsOfDesign(volume, journal, DivergenceDecisionsBound.Default), threshold)),
            sources,
            clock,
            NoProposedApis.Instance);
        read = new ReadCatalogueUseCase(sources, sources, threshold, clock, SignedInUser.MemberOf());
    }

    [Given(@"^(\S+) v(\S+), (?:de |d')(\S+), importée dans Microcks$")]
    public void AnApiOfATeamImported(string name, string version, string team)
    {
        var api = ApiIdentity.Of(name, version);
        sources.Bind(new TeamBinding(new TeamSpaceId(team), new RepositoryScope(Forge.GitHub, team + "/" + name)));
        sources.ImportApi(new ImportedApi(api, [new RepositoryName(Forge.GitHub, team + "/" + name)], []));
        imported[name] = (api, new TeamSpaceId(team));
    }

    [Given(@"^le trafic de recette d'(\S+) a montré sur (\S+ \S+) le champ status hors de son enum le (\S+) à (\S+)$")]
    public void TheTrafficShowedTheDivergenceOnce(string name, string operation, string day, string time) =>
        Shown(name, operation, [At(day, time)]);

    [Given(@"^le trafic de recette d'(\S+) a montré sur (\S+ \S+) le champ status hors de son enum le (\S+) à (\S+) puis le (\S+) à (\S+)$")]
    public void TheTrafficShowedTheDivergenceTwice(string name, string operation, string day, string time, string laterDay, string laterTime) =>
        Shown(name, operation, [At(day, time), At(laterDay, laterTime)]);

    /// <summary>That many divergences, each of a field of its own, the first seen in that hour, each next one an hour later.</summary>
    [Given(@"^le trafic de recette d'(\S+) a montré (\d+) écarts sur (\S+ \S+), le premier le (\S+) à (\S+), puis un par heure$")]
    public void TheTrafficShowedDivergencesHourByHour(string name, int count, string operation, string day, string time)
    {
        shownOn = new OperationKey(operation);
        Count(name, Enumerable.Range(0, count).Select(rank => (At(day, time) + TimeSpan.FromHours(rank), (IEnumerable<DivergenceKey>)[Field("field-" + rank)])));
    }

    [Given(@"^(\S+) a accepté cet écart en ignorant sa règle pour (\S+)$")]
    public void TheTeamAcceptedTheDivergence(string team, string name) => journal.Record(
        new TeamSpaceId(team),
        new DivergenceDecided(
            new DivergenceVerdict(new DivergenceSubject(imported[name].Api, new DivergencePoint(shownOn, StatusOutsideEnum)), DivergenceChoice.RuleIgnored),
            new DivergenceStamp(new Decider("ines"), At("2026-12-09", "09:00"))),
        DivergenceDecisionsBound.Standard,
        _ => true);

    [When(@"^Karim ouvre le catalogue le (\S+) à (\S+)$")]
    public async Task KarimOpensTheCatalogue(string day, string time)
    {
        clock.Now = At(day, time);
        await project.HandleAsync(new ProjectCatalogueCommand(PassId.New()), TestContext.Current.CancellationToken);
        opened = await read.HandleAsync(new ReadCatalogueQuery(CatalogueScopeChoice.All, null), TestContext.Current.CancellationToken);
    }

    [Then(@"^le panneau « Changements récents » montre l'écart d'(\S+) sur (\S+ \S+), (\S+) de (\S+) dans la réponse (\d+), vu le (\S+) à (\S+)$")]
    public void ThePanelShowsTheDivergence(string name, string operation, string rule, string field, string status, string day, string time) =>
        Assert.Equal(
            new RecentDivergenceViewModel(new ApiName(name), operation, rule, status, field, At(day, time)),
            Assert.Single(Opened().RecentDivergences));

    [Then(@"^le panneau « Changements récents » ne montre aucun écart$")]
    public void ThePanelShowsNoDivergence()
    {
        Assert.Single(Opened().Apis);
        Assert.Empty(Opened().RecentDivergences);
    }

    [Then(@"^le panneau « Changements récents » montre (\d+) écarts, vus du (\S+) à (\S+) au (\S+) à (\S+)$")]
    public void ThePanelShowsTheMostRecent(int count, string firstDay, string firstTime, string lastDay, string lastTime)
    {
        var seen = Opened().RecentDivergences.Select(divergence => divergence.SeenAt).ToList();
        Assert.Equal(count, seen.Count);
        Assert.Equal((At(firstDay, firstTime), At(lastDay, lastTime)), (seen[0], seen[^1]));
        Assert.Equal(seen.OrderDescending(), seen);
    }

    /// <summary>The value of status out of its enum, counted in each of these hours.</summary>
    private void Shown(string name, string operation, IEnumerable<DateTimeOffset> hours)
    {
        shownOn = new OperationKey(operation);
        Count(name, hours.Select(hour => (hour, (IEnumerable<DivergenceKey>)[StatusOutsideEnum])));
    }

    private CatalogueViewModel Opened() => opened ?? throw new InvalidOperationException("the catalogue has not been opened");

    /// <summary>The counts one replica of the team space kept for the API, hour by hour: its calls and the divergences of each hour.</summary>
    private void Count(string name, IEnumerable<(DateTimeOffset Hour, IEnumerable<DivergenceKey> Divergences)> hours)
    {
        var (api, team) = imported[name];
        var counted = hours.ToList();
        volume.Save(ReplicaTrafficCounts.Recall(team, new ReplicaId("replica-" + name), new CountedReceptions(
            new CountedPeriod(new CountingSince(counted[0].Hour), counted[^1].Hour + TimeSpan.FromMinutes(10)),
            HourlyCounts.Of(counted.Select(hour => KeyValuePair.Create(new ApiHour(api, CountedHour.Of(hour.Hour)), ApiTrafficCounts.Of(
            [
                KeyValuePair.Create<ICountedTraffic, CallCount>(new CountedOperation(shownOn), new CallCount(120)),
                .. hour.Divergences.Select(divergence => KeyValuePair.Create<ICountedTraffic, CallCount>(new CountedDivergence(shownOn, divergence), new CallCount(3))),
            ])))))));
    }

    private static DivergenceKey Field(string name) =>
        new(new DivergencePlace("200", new DivergenceField(DivergenceLocation.Body, new FieldPath([name]))), DivergenceRule.FieldNotDeclared);

    private static DateTimeOffset At(string day, string time) =>
        DateTimeOffset.Parse(day + "T" + time + ":00Z", System.Globalization.CultureInfo.InvariantCulture);
}
