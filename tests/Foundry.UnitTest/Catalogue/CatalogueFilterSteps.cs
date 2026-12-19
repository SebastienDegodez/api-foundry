// Bindings of catalogue-filters.feature: the filters of the catalogue and the date of its last verification at the
// use-case level (EP-001-S02, FR-101, NFR-03). The catalogue verified is the document the last pass of the projection
// kept, seeded in the in-memory store of the catalogue (KeptCatalogue) as that pass wrote it, at the clock of the pass; a
// person reads it (ReadCatalogueUseCase) under the filter they chose, at the clock of the instance, against the staleness
// threshold of the instance. The reading takes no Microcks gateway: no double of Microcks stands here, and a Microcks
// stopped changes nothing the reading is given. The teams of a person are those of their token the entry point keeps: the
// administration group never is one, so Nadia has none here.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.RegularExpressions;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Reqnroll;
using Foundry.UnitTest.Authorization;

namespace Foundry.UnitTest.Catalogue;

[Binding]
[Scope(Tag = "catalogue-filters")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed partial class CatalogueFilterSteps
{
    private const string Common = "API commune";
    private const string Unknown = "propriétaire inconnu";
    private const string StaleMark = "ancienne · ";

    private readonly KeptCatalogue store = new();
    private readonly InstanceClock clock = new();
    private readonly Dictionary<string, IReadOnlyList<TeamSpaceId>> teamsOf = new(StringComparer.Ordinal) { ["Karim"] = [] };
    private readonly List<string> catalogued = [];
    private StalenessThreshold threshold = new(TimeSpan.FromDays(7));
    private CatalogueViewModel? opened;

    [Given(@"^le catalogue vérifié compte ces 4 API :$")]
    public async Task TheVerifiedCatalogueHoldsTheseApis(DataTable apis) =>
        await store.WriteAsync(InternalCatalogue.Of(apis.Rows.Select(row => Entry(row["API"], row["version"], row["propriétaire"])).ToList(), PassClock.Now), TestContext.Current.CancellationToken);

    [Given(@"^Lucas est membre de (\S+) et de (\S+)$")]
    public void LucasBelongsTo(string first, string second) => teamsOf["Lucas"] = [new TeamSpaceId(first), new TeamSpaceId(second)];

    [Given(@"^Nadia n'a que le groupe d'administration$")]
    public void NadiaHasOnlyTheAdministrationGroup() => teamsOf["Nadia"] = [];

    [Given(@"^le seuil d'ancienneté est de (\d+) jours$")]
    public void TheStalenessThresholdIs(int days) => threshold = new StalenessThreshold(TimeSpan.FromDays(days));

    /// <summary>The last pass of the projection, at the clock of the pass, then the clock of the instance that many minutes later.</summary>
    [Given(@"^la dernière vérification du catalogue date de (\d+) minutes$")]
    public async Task TheLastVerificationIsMinutesOld(int minutes)
    {
        await store.WriteAsync((await store.ReadAsync(TestContext.Current.CancellationToken)) ?? InternalCatalogue.Of([], PassClock.Now), TestContext.Current.CancellationToken);
        clock.Now = PassClock.Now + TimeSpan.FromMinutes(minutes);
    }

    /// <summary>
    /// No pass verifies the catalogue again: the store keeps the document of the last one. The reading is given no Microcks
    /// gateway, so nothing of Microcks is set here.
    /// </summary>
    [Given(@"^Microcks est arrêté depuis la dernière vérification$")]
    public void MicrocksIsStopped() => store.KeepTheLastPass();

    [When(@"^(\S+) choisit le filtre « ([^»]+) »$")]
    public async Task APersonChoosesTheFilter(string person, string filter)
    {

        opened = (await Read(teamsOf[person], Scope(filter), null));
    }

    [When(@"^Karim choisit le filtre « ([^»]+) » et (aucun protocole|le protocole REST)$")]
    public async Task KarimChoosesTheFilters(string filter, string protocol)
    {

        opened = (await Read(teamsOf["Karim"], Scope(filter), protocol == "aucun protocole" ? null : ApiProtocol.Rest));
    }

    [When(@"^Karim ouvre le catalogue$")]
    public async Task KarimOpensTheCatalogue()
    {
        opened = (await Read(teamsOf["Karim"], CatalogueScopeChoice.All, null));
    }

    [When(@"^Karim ouvre le catalogue (7 jours exactement|7 jours et 1 heure) après la dernière vérification$")]
    public async Task KarimOpensTheCatalogueLater(string delay)
    {
        clock.Now = PassClock.Now + (delay == "7 jours exactement" ? TimeSpan.FromDays(7) : TimeSpan.FromDays(7) + TimeSpan.FromHours(1));
        opened = (await Read(teamsOf["Karim"], CatalogueScopeChoice.All, null));
    }

    [Then(@"^le catalogue liste (les 4 API|une liste vide|\S+ seule)$")]
    public void TheCatalogueLists(string listed) =>
        Assert.Equal(Expected(listed), Opened().Apis.Select(api => api.Api.Name.Value));

    [Then(@"^la page affiche « ([^»]+) »$")]
    public void ThePageShows(string mention)
    {
        var age = AgeMention().Match(mention);
        Assert.True(age.Success, "a mention of the age of the last verification: " + mention);
        Assert.Equal(Age(age.Groups["age"].Value), Opened().Age);
        Assert.Equal(mention.StartsWith(StaleMark, StringComparison.Ordinal), Opened().Stale);
    }

    [Then(@"^la page (n'est pas|est) marquée « ancienne »$")]
    public void ThePageIsMarkedStale(string marked) => Assert.Equal(marked == "est", Opened().Stale);

    private async Task<CatalogueViewModel> Read(IReadOnlyList<TeamSpaceId> teams, CatalogueScopeChoice scope, ApiProtocol? protocol) =>
        await new ReadCatalogueUseCase(store, new NoKeptOperations(), threshold, clock, SignedInUser.MemberOf([.. teams.Select(team => team.Value)]))
            .HandleAsync(new ReadCatalogueQuery(scope, protocol), TestContext.Current.CancellationToken);

    private CatalogueViewModel Opened() => opened ?? throw new InvalidOperationException("the catalogue has not been opened");

    /// <summary>An API of the catalogue as the last pass kept it: REST, owned as its row tells (a team, common or unknown).</summary>
    private CatalogueEntry Entry(string name, string version, string owner)
    {
        catalogued.Add(name);
        catalogued.Sort(StringComparer.OrdinalIgnoreCase);
        return new CatalogueEntry(new ServedApi(ApiIdentity.Of(name, version), ApiProtocol.Rest), new ApiImport(Owner(owner), new ImportDate(null)));
    }

    private static ApiOwner Owner(string owner) => owner switch
    {
        Common => ApiOwner.Common(),
        Unknown => ApiOwner.Unknown(),
        _ => ApiOwner.Of([new TeamSpaceId(owner)]),
    };

    private List<string> Expected(string listed) => listed switch
    {
        "les 4 API" => [.. catalogued],
        "une liste vide" => [],
        _ => [listed[..listed.IndexOf(' ', StringComparison.Ordinal)]],
    };

    private static CatalogueScopeChoice Scope(string filter) => filter switch
    {
        "Toutes" => CatalogueScopeChoice.All,
        "Mes API" => CatalogueScopeChoice.Mine,
        "Communes" => CatalogueScopeChoice.Common,
        _ => throw new ArgumentException("no such filter of the catalogue: " + filter, nameof(filter)),
    };

    /// <summary>« 8 min », « 7 j », « 7 j 1 h »: the age the page shows, read back as a duration.</summary>
    private static TimeSpan Age(string shown) =>
        AgePart().Matches(shown).Aggregate(TimeSpan.Zero, (age, part) => age + Unit(part.Groups["unit"].Value) * int.Parse(part.Groups["count"].Value, CultureInfo.InvariantCulture));

    private static TimeSpan Unit(string unit) => unit switch
    {
        "j" => TimeSpan.FromDays(1),
        "h" => TimeSpan.FromHours(1),
        _ => TimeSpan.FromMinutes(1),
    };

    [GeneratedRegex(@"^(?:ancienne · )?vérifié il y a (?<age>.+)$")]
    private static partial Regex AgeMention();

    [GeneratedRegex(@"(?<count>\d+) (?<unit>j|h|min)\b")]
    private static partial Regex AgePart();
}
