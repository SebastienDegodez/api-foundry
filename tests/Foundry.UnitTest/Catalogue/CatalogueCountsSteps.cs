// Bindings of catalogue-counts.feature: the counts of the catalogue and its order at the use-case level (EP-001-S19,
// FR-101, NFR-03). The catalogue verified is the document the last pass of the projection kept, seeded in the in-memory
// store of the catalogue (KeptCatalogue) at the clock of the pass; a person reads it (ReadCatalogueUseCase) under the
// filters and the order they chose, at that same clock. Foundry counts and sorts: the steps read its answer as it is.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.Authorization;
using Reqnroll;

namespace Foundry.UnitTest.Catalogue;

[Binding]
[Scope(Tag = "catalogue-counts")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class CatalogueCountsSteps
{
    private const string Common = "API commune";
    private const string Never = "jamais";
    private const string Unknown = "propriétaire inconnu";

    private readonly KeptCatalogue store = new();
    private readonly InstanceClock clock = new();
    private IReadOnlyList<string> lucasTeams = [];
    private CatalogueViewModel? opened;

    /// <summary>As many REST, Events or GraphQL APIs of each owner as the row counts, each named after its owner and its rank.</summary>
    [Given(@"^le catalogue vérifié compte ces API :$")]
    public async Task TheVerifiedCatalogueHoldsTheseApis(DataTable apis) =>
        await store.WriteAsync(InternalCatalogue.Of(
            [.. apis.Rows.SelectMany(row => Enumerable.Range(1, int.Parse(row["API"], CultureInfo.InvariantCulture))
                .Select(rank => Entry($"{row["propriétaire"]}-{row["protocole"]}-{rank}", Owner(row["propriétaire"]), Protocol(row["protocole"]))))],
            PassClock.Now), TestContext.Current.CancellationToken);

    /// <summary>REST APIs of payments-team whose divergences were last checked that long before the pass; « jamais », no traffic observed.</summary>
    [Given(@"^le catalogue vérifié compte ces API, vérifiées par leur trafic :$")]
    public async Task TheVerifiedCatalogueHoldsTheseCheckedApis(DataTable apis) =>
        await store.WriteAsync(InternalCatalogue.Of(
            [.. apis.Rows.Select(row => Checked(Entry(row["API"], ApiOwner.Of([new TeamSpaceId("payments-team")]), ApiProtocol.Rest), row["dernière vérification"]))],
            PassClock.Now), TestContext.Current.CancellationToken);

    [Given(@"^Lucas est membre de (\S+) et de (\S+)$")]
    public void LucasBelongsTo(string first, string second) => lucasTeams = [first, second];

    [When(@"^Lucas choisit « ([^»]+) » et (tous les protocoles|REST)$")]
    public async Task LucasChoosesTheFilters(string scope, string protocol) =>
        opened = await Read(new ReadCatalogueQuery(Scope(scope), protocol == "REST" ? ApiProtocol.Rest : null));

    [When(@"^Karim trie le catalogue par « ([^»]+) »$")]
    public async Task KarimSortsTheCatalogue(string order) =>
        opened = await Read(new ReadCatalogueQuery(CatalogueScopeChoice.All, null) { Order = Order(order) });

    [Then(@"^l'en-tête compte (\d+) API et (\d+) équipes$")]
    public void TheHeaderCounts(int apis, int teams) =>
        Assert.Equal((apis, teams), (Opened().Counts.Apis, Opened().Counts.Teams));

    [Then(@"^les pastilles portent « Mes API · (\d+) », « Communes · (\d+) » et « Toutes · (\d+) »$")]
    public void TheScopeChipsCarry(int mine, int common, int all) =>
        Assert.Equal((mine, common, all), (Opened().Counts.Scopes.Mine, Opened().Counts.Scopes.Common, Opened().Counts.Scopes.All));

    [Then(@"^le catalogue liste (.+)$")]
    public void TheCatalogueLists(string listed) =>
        Assert.Equal(listed.Split(", "), Opened().Apis.Select(api => api.Api.Name.Value));

    private async Task<CatalogueViewModel> Read(ReadCatalogueQuery query) =>
        await new ReadCatalogueUseCase(store, new NoKeptOperations(), new StalenessThreshold(TimeSpan.FromDays(7)), clock, SignedInUser.MemberOf([.. lucasTeams]))
            .HandleAsync(query, TestContext.Current.CancellationToken);

    private CatalogueViewModel Opened() => opened ?? throw new InvalidOperationException("the catalogue has not been opened");

    private static CatalogueEntry Entry(string name, ApiOwner owner, ApiProtocol protocol) =>
        new(new ServedApi(ApiIdentity.Of(name, "1.0.0"), protocol), new ApiImport(owner, new ImportDate(null)));

    /// <summary>The entry with no divergence, checked that long before the pass (« il y a 2 h », « il y a 40 min »); « jamais » leaves it unobserved.</summary>
    private static CatalogueEntry Checked(CatalogueEntry entry, string lastCheck) => lastCheck == Never
        ? entry
        : entry.ObservedAs(TrafficDivergences.Of(new DivergenceCounts(0, 0, 0), PassClock.Now - Ago(lastCheck)));

    private static TimeSpan Ago(string lastCheck)
    {
        var parts = lastCheck.Split(' ');
        var count = int.Parse(parts[3], CultureInfo.InvariantCulture);
        return parts[4] == "h" ? TimeSpan.FromHours(count) : TimeSpan.FromMinutes(count);
    }

    /// <summary>« API commune », « propriétaire inconnu », or one team or two (« checkout-team et payments-team »).</summary>
    private static ApiOwner Owner(string owner) => owner switch
    {
        Common => ApiOwner.Common(),
        Unknown => ApiOwner.Unknown(),
        _ => ApiOwner.Of(owner.Split(" et ").Select(team => new TeamSpaceId(team))),
    };

    private static ApiProtocol Protocol(string protocol) => protocol switch
    {
        "Événements" => ApiProtocol.Events,
        "GraphQL" => ApiProtocol.GraphQl,
        _ => ApiProtocol.Rest,
    };

    private static CatalogueScopeChoice Scope(string scope) => scope switch
    {
        "Mes API" => CatalogueScopeChoice.Mine,
        _ => CatalogueScopeChoice.All,
    };

    private static CatalogueOrderChoice Order(string order) => order switch
    {
        "nom" => CatalogueOrderChoice.Name,
        _ => CatalogueOrderChoice.LastVerification,
    };
}
