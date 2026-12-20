// Bindings of catalogue-reliability.feature: the « Fiabilité du catalogue » panel at the use-case level (EP-001-S20,
// FR-102, FR-104). The catalogue verified is the document the last pass of the projection kept, seeded in the in-memory
// store of the catalogue (KeptCatalogue); a person reads it (ReadCatalogueUseCase) under « Mes API », which the panel never
// follows. Foundry counts: the steps read its answer as it is.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.Authorization;
using Reqnroll;

namespace Foundry.UnitTest.Catalogue;

[Binding]
[Scope(Tag = "catalogue-reliability")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class CatalogueReliabilitySteps
{
    private static readonly ApiOwner Karim = ApiOwner.Of([new TeamSpaceId("checkout-team")]);

    private readonly KeptCatalogue store = new();
    private CatalogueViewModel? opened;

    /// <summary>As many APIs as each row counts, of its protocol, with a contract or without, its traffic observed or not.</summary>
    [Given(@"^le catalogue vérifié compte ces API :$")]
    public async Task TheVerifiedCatalogueHoldsTheseApis(DataTable apis) =>
        await Keep(apis.Rows.SelectMany((row, group) => Enumerable.Range(1, Count(row["API"])).Select(rank => Entry(row, $"api-{group}-{rank}"))));

    [Given(@"^le catalogue vérifié compte ces API et leurs exemples :$")]
    public async Task TheVerifiedCatalogueHoldsTheseExamples(DataTable apis) =>
        await Keep(apis.Rows.Select(row => Rest(row["API"], Karim).ExaminedAs(Examples(Count(row["exemples relus"]), Count(row["exemples vérifiés"])))));

    [Given(@"^le catalogue n'a jamais été vérifié$")]
    public void TheCatalogueWasNeverVerified()
    {
        // No pass kept any document: the store holds none.
    }

    [When(@"^Karim ouvre le catalogue sous « Mes API »$")]
    public async Task KarimOpensMyApis() =>
        opened = await new ReadCatalogueUseCase(store, new NoKeptOperations(), new StalenessThreshold(TimeSpan.FromDays(7)), new InstanceClock(), SignedInUser.MemberOf("checkout-team"))
            .HandleAsync(new ReadCatalogueQuery(CatalogueScopeChoice.Mine, null), TestContext.Current.CancellationToken);

    [Then(@"^le panneau montre « Contrats confrontés au trafic (\d+) / (\d+) »$")]
    public void ThePanelShowsTheContractsConfrontedWithTraffic(int confronted, int contracts) =>
        Assert.Equal((confronted, contracts), (Reliability().TrafficConfronted.Count, Reliability().TrafficConfronted.Of));

    [Then(@"^le panneau montre « Exemples rejoués dans Microcks (\d+) »$")]
    public void ThePanelShowsTheExamplesReplayed(int replayed) => Assert.Equal(replayed, Reliability().ReplayedExamples);

    [Then(@"^le panneau montre « API avec propriétaire (\d+) / (\d+) »$")]
    public void ThePanelShowsTheOwnedApis(int owned, int apis) =>
        Assert.Equal((owned, apis), (Reliability().Owned.Count, Reliability().Owned.Of));

    [Then(@"^le panneau ne montre aucun compte$")]
    public void ThePanelShowsNoCount() => Assert.Null(Opened().Reliability);

    private async Task Keep(IEnumerable<CatalogueEntry> entries) =>
        await store.WriteAsync(InternalCatalogue.Of([.. entries], PassClock.Now), TestContext.Current.CancellationToken);

    private CatalogueViewModel Opened() => opened ?? throw new InvalidOperationException("the catalogue has not been opened");

    private CatalogueReliabilityViewModel Reliability() => Opened().Reliability ?? throw new InvalidOperationException("the panel shows no count");

    private static int Count(string count) => int.Parse(count, CultureInfo.InvariantCulture);

    /// <summary>An API of a row: of its protocol and its owner, with a contract or without, its traffic observed in the window or not.</summary>
    private static CatalogueEntry Entry(DataTableRow row, string name)
    {
        var owner = Owner(row.TryGetValue("propriétaire", out var named) ? named : "payments-team");
        var api = new ServedApi(ApiIdentity.Of(name, "1.0.0"), row.TryGetValue("protocole", out var protocol) && protocol == "Événements" ? ApiProtocol.Events : ApiProtocol.Rest);
        var entry = row.TryGetValue("contrat", out var contract) && contract == "sans"
            ? CatalogueEntry.WithoutContract(api, owner, new ContractProposal(new Foundry.Domain.Catalogue.ProposalReview(ProposalReviewState.InReview, new ReviewDates(PassClock.Now, null)), new ProposedShape([])))
            : new CatalogueEntry(api, new ApiImport(owner, new ImportDate(null)));
        return row.TryGetValue("trafic observé", out var observed) && observed == "oui"
            ? entry.ObservedAs(TrafficDivergences.Of(new DivergenceCounts(0, 0, 0), PassClock.Now - TimeSpan.FromHours(1)))
            : entry;
    }

    private static CatalogueEntry Rest(string name, ApiOwner owner) =>
        new(new ServedApi(ApiIdentity.Of(name, "1.0.0"), ApiProtocol.Rest), new ApiImport(owner, new ImportDate(null)));

    private static ApiOwner Owner(string owner) => owner switch
    {
        "API commune" => ApiOwner.Common(),
        "propriétaire inconnu" => ApiOwner.Unknown(),
        _ => ApiOwner.Of([new TeamSpaceId(owner)]),
    };

    /// <summary>That many examples reviewed by a person and delivered, the first <paramref name="verified"/> of them replayed with success in Microcks.</summary>
    private static ApiExamples Examples(int reviewed, int verified) => ApiExamples.Of(Enumerable.Range(1, reviewed).Select(rank => new DeliveredApiExample(
        new ExampleOfOperation(new OperationKey("POST /refunds"), $"example-{rank:0000}"),
        new ExampleTrace(
            new ExampleMaking(new ExampleAnswer("nominal", "201"), ["dictionary"]),
            new ExampleProof(
                new ExampleEndorsement(new ExampleReviewer("Inès Garnier", PassClock.Now.AddDays(-2)), PassClock.Now.AddDays(-1)),
                rank <= verified ? new ExampleReplay(ReplayOutcome.Passed, PassClock.Now.AddHours(-3)) : null)))));
}
