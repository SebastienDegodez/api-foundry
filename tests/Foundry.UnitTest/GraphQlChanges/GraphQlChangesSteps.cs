// Bindings of graphql-changes.feature: the comparison of a proposed version of a GraphQL API at the use-case level (FR-301,
// FR-303, FR-304, NFR-03). A pass of the projection compares the schema of tests/Resources/reference/graphql-changes/, changed as the
// step says, through the real shape reader and diff.classifier v1, as for a REST API and an Events one; NotifyConsumerTeamsUseCase
// then tells the subscribed teams. Karim reads the « Changements » page in the words of the page, the catalogue and the notices;
// films-team reviews its guide. Microcks, the bindings, the forge and the store are the in-memory doubles of ProposedVersionSources.
using System.Diagnostics.CodeAnalysis;
using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.TeamContext;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.MigrationGuides;
using Foundry.UnitTest.NominalExamples;
using Reqnroll;

namespace Foundry.UnitTest.GraphQlChanges;

[Binding]
[Scope(Tag = "graphql-changes")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class GraphQlChangesSteps : IDisposable
{
    private const string Api = "films-graph";
    private const string Owner = "films-team";

    private static readonly RepositoryName Repository = new(Forge.GitHub, "acme/films-contracts");
    private static readonly StalenessThreshold Threshold = new(TimeSpan.FromDays(7));

    // What a step says a pull request changes: the text of the schema it replaces, and by what.
    private static readonly Dictionary<string, (string Was, string Becomes)> Edits = new()
    {
        ["Film.rating est retiré"] = ("  rating: Float\n", ""),
        ["Film.rating est déprécié"] = ("rating: Float", "rating: Float @deprecated(reason: \"Lisez score\")"),
        ["locale, obligatoire et sans valeur est ajouté à film"] = ("film(id: String!)", "film(id: String!, locale: String!)"),
        ["locale, obligatoire, « fr » par défaut est ajouté à film"] = ("film(id: String!)", "film(id: String!, locale: String! = \"fr\")"),
        ["locale, facultatif est ajouté à film"] = ("film(id: String!)", "film(id: String!, locale: String)"),
        ["Film.title ne peut plus être vide"] = ("title: String\n", "title: String!\n"),
        ["Director.name peut désormais être vide"] = ("name: String!", "name: String"),
        ["ReviewInput.comment devient obligatoire"] = ("comment: String = \"sans commentaire\"", "comment: String!"),
        ["ReviewInput.stars devient facultatif"] = ("input ReviewInput {\n  stars: Int!", "input ReviewInput {\n  stars: Int"),
        ["HORROR est ajouté à Genre"] = ("  DRAMA\n", "  DRAMA\n  HORROR\n"),
        ["DRAMA est retiré de Genre"] = ("  DRAMA\n", ""),
        ["la requête shop devient store"] = ("  shop: Shop", "  store: Shop"),
        ["addReview devient review"] = ("addReview(", "review("),
        ["reviewAdded devient reviewPosted"] = ("reviewAdded(", "reviewPosted("),
        ["Shop remplace Director dans SearchResult"] = ("Film | Director", "Film | Shop"),
        ["Shop.city devient d'un type que le schéma ne déclare pas"] = ("city: String!", "city: Place!"),
    };

    private readonly DirectoryInfo teamSpaces = Directory.CreateTempSubdirectory("foundry-graphql-changes-teams-");
    private readonly DirectoryInfo decisions = Directory.CreateTempSubdirectory("foundry-graphql-changes-decisions-");
    private readonly ProposedVersionSources sources = new();
    private readonly PassTime clock = new();
    private readonly KeptReviews reviews = new();
    private readonly NoKeptOperations operations = new();
    private string held = string.Empty;
    private string proposed = string.Empty;
    private ApiChangesViewModel? opened;

    public void Dispose()
    {
        teamSpaces.Delete(recursive: true);
        decisions.Delete(recursive: true);
    }

    [Given(@"^films-graph v1\.0\.0, API GraphQL de films-team, importée dans Microcks$")]
    public void TheApiInForce()
    {
        sources.Bind(new TeamBinding(new TeamSpaceId(Owner), new RepositoryScope(Forge.GitHub, Repository.Value)));
        sources.ImportWithoutContract(new ImportedApi(ApiIdentity.Of(Api, "1.0.0"), [Repository], []) { Protocol = ImportedApiProtocol.GraphQl, ImportedAt = clock.Now.AddDays(-8) });
        held = Reference("1.0.0");
    }

    [Given(@"^checkout-team abonnée à toute l'API films-graph$")]
    public Task SubscribedToTheWholeApi() => SubscribeAsync("checkout-team", null);

    [Given(@"^(\S+) abonnée à (QUERY \S+) de films-graph$")]
    public Task SubscribedToAQuery(string team, string operation) => SubscribeAsync(team, operation);

    [Given(@"^une PR qui garde films-graph v1\.0\.0, où (?!le schéma est trop grand)(.+)$")]
    [When(@"^une PR garde films-graph v1\.0\.0, où (.+)$")]
    public Task APullRequestKeepsTheVersion(string change)
    {
        var (was, becomes) = Edits[change];
        Assert.Contains(was, held, StringComparison.Ordinal);
        return ProposeAsync(held.Replace(was, becomes, StringComparison.Ordinal));
    }

    [Given(@"^une PR qui garde films-graph v1\.0\.0, où le schéma est trop grand$")]
    public Task APullRequestTooLarge() => ProposeAsync(held + "\n#" + new string('x', 3 * 1024 * 1024));

    [Given(@"^une PR qui propose films-graph v(\S+), où le schéma est réécrit$")]
    public Task APullRequestWritesTheSchemaOtherwise(string version) =>
        ProposeAsync(Reference("1.0.0-rewritten").Replace("films-graph : 1.0.0", "films-graph : " + version, StringComparison.Ordinal));

    [When(@"^la PR est fusionnée et Microcks importe le nouveau schéma$")]
    public async Task ThePullRequestIsMerged()
    {
        sources.End(7, new PullRequestOutcome(PullRequestState.Merged, clock.Now.AddHours(1)));
        held = proposed;
        clock.Now = clock.Now.AddHours(2);
        await PassAsync();
    }

    [When(@"^Karim ouvre la page « Changements » de films-graph$")]
    public async Task KarimOpensTheChangesPage() => opened = await PageAsync(null);

    [When(@"^films-team publie le guide « (.+) » pour ce changement$")]
    public async Task TheOwnerPublishesTheGuide(string explanation)
    {
        var owner = SignedInUser.MemberOf(Owner);
        var review = await new ReviewMigrationGuidesUseCase(sources, operations, reviews, owner).HandleAsync(new ReviewMigrationGuidesQuery(new ApiName(Api)), Token);
        var guide = Assert.Single(review.Guides);
        Assert.Null(guide.Calls);
        await new AcceptMigrationGuideUseCase(sources, operations, reviews, clock, owner)
            .HandleAsync(new AcceptMigrationGuideCommand(new ApiName(Api), new MigrationGuideId(guide.Id), new GuideExplanation(explanation)), Token);
    }

    [Then(@"^la page compare la version (\S+) à la version (\S+)$")]
    public void ThePageComparesTheVersions(string current, string proposing) =>
        Assert.Equal((current, proposing), (Comparison().CurrentVersion, Comparison().ProposedVersion));

    [Then(@"^la page titre cette comparaison « (.+) »$")]
    public void ThePageNamesTheComparison(string title) => Assert.Equal(title, Said(ChangesContextWords.Versions(Comparison())));

    [Then(@"^la page montre ces changements :$")]
    public void ThePageShowsTheseChanges(DataTable expected)
    {
        Assert.True(opened!.GraphQl);
        Assert.Equal(
            expected.Rows.Select(row => (row["élément"], row["utilisé par"], row["changement"], row["classement"])).Order(),
            Comparison().Operations.SelectMany(operation => operation.Changes.Select(change => (
                Said(GraphQlChangeWords.Kind(operation.GraphQl!)) + " " + operation.GraphQl!.Name, string.Join(", ", operation.GraphQl.Calls), Described(change), Verdict(change)))).Order());
    }

    [Then(@"^la page classe « (.+) » comme (\S+)$")]
    public void ThePageClassifies(string change, string verdict) =>
        Assert.Equal(verdict, Verdict(Assert.Single(Comparison().Operations.SelectMany(operation => operation.Changes), shown => Described(shown) == change)));

    [Then(@"^au catalogue, la carte de films-graph porte « changement cassant »$")]
    public async Task TheCardTellsTheBreak() => Assert.True((await CardAsync()).Breaking);

    [Then(@"^au catalogue, la carte de films-graph ne porte pas « changement cassant »$")]
    public async Task TheCardTellsNoBreak() => Assert.False((await CardAsync()).Breaking);

    [Then(@"^sous « (.+) », la page montre le guide « (.+) », relu par (\S+)$")]
    public void ThePageShowsTheGuide(string change, string explanation, string team)
    {
        var guided = Assert.Single(Comparison().Operations.SelectMany(operation => operation.Changes), shown => Described(shown) == change);
        Assert.Equal((true, explanation, team), (guided.Guide!.Published, guided.Guide.Explanation, guided.Guide.ReviewedBy));
    }

    [Then(@"^l'espace de (\S+) montre l'avis de films-graph v(\S+) → v(\S+) sur (.+)$")]
    public async Task TheTeamSpaceShowsTheNotice(string team, string current, string proposing, string operation)
    {
        var notice = Assert.Single((await NoticesAsync(team)).Notices);
        Assert.Equal((Api, current, proposing), (notice.Api, notice.CurrentVersion, notice.ProposedVersion));
        var noticed = Assert.Single(notice.Operations);
        Assert.Equal((operation, team), (noticed.Operation, noticed.SubscribedTeam));
    }

    [Then(@"^(\S+) ne reçoit aucun avis$")]
    public async Task TheTeamReceivesNoNotice(string team) => Assert.Empty((await NoticesAsync(team)).Notices);

    [Then(@"^la page montre un changement cassant, fusionné$")]
    public void ThePageShowsTheMergedChange() => Assert.Equal((VersionComparisonViewModel.Merged, "cassant"), (Comparison().State, Verdict(OnlyChange(opened!))));

    [Then(@"^depuis la version (\S+), Karim lit ce même changement$")]
    public async Task KarimReadsTheChangeSince(string version) => Assert.Equal("champ rating retiré", Described(OnlyChange(await PageAsync(version))));

    [Then(@"^la page n'annonce aucun changement$")]
    public void ThePageAnnouncesNoChange()
    {
        Assert.True(opened!.GraphQl);
        Assert.All(opened.Comparisons, comparison => Assert.False(comparison.Unavailable));
        Assert.Empty(opened.Comparisons.SelectMany(comparison => comparison.Operations));
        Assert.Empty(opened.Comparisons.SelectMany(comparison => comparison.NotCompared.Places));
    }

    [Then(@"^la page dit que Foundry n'a pas comparé le type (\S+)$")]
    public void ThePageSaysWhatWasNotCompared(string type)
    {
        var place = Assert.Single(Comparison().NotCompared.Places);
        Assert.Equal(("undeclared", type), (place.Kind, Assert.Single(place.Location)));
    }

    [Then(@"^la page dit que Foundry n'a pas pu classer les changements$")]
    public void ThePageSaysItCouldNotCompare() => Assert.True(Comparison().Unavailable);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Task ProposeAsync(string schema)
    {
        proposed = schema;
        sources.Open(Repository, 7, "a1b2c3d", "films-graph.graphql", schema);
        return PassAsync();
    }

    private async Task PassAsync()
    {
        await ProposedGraphQlPass.Over(sources, () => held, clock).HandleAsync(new ProjectCatalogueCommand(PassId.New()), Token);
        await new NotifyConsumerTeamsUseCase(sources, operations, new TeamContextConsumerTeams(
                new TeamSpaceServices(new FileSystemTeamServices(teamSpaces.FullName)), new TeamSpaceSubscriptions(Subscriptions())), Notices())
            .HandleAsync(new NotifyConsumerTeamsCommand(PassId.New()), Token);
    }

    private Task<ApiChangesViewModel> PageAsync(string? since) =>
        new ReadApiChangesUseCase(sources, operations, reviews, new CatalogueFreshness(Threshold, clock), SignedInUser.MemberOf("checkout-team"))
            .HandleAsync(new ReadApiChangesQuery(new ApiName(Api)) { Since = since }, Token);

    private async Task<CatalogueApiViewModel> CardAsync() =>
        Assert.Single((await new ReadCatalogueUseCase(sources, operations, Threshold, clock, SignedInUser.MemberOf())
            .HandleAsync(new ReadCatalogueQuery(CatalogueScopeChoice.All, null), Token)).Apis);

    private Task SubscribeAsync(string team, string? operation) =>
        new DeclareSubscriptionUseCase(Subscriptions(), clock, SignedInUser.MemberOf(team))
            .HandleAsync(new DeclareSubscriptionCommand(new TeamSpaceId(team), SubscriptionSubject.Named(Api, operation)!), Token);

    private Task<ConsumerNoticesViewModel> NoticesAsync(string team) =>
        new ReadConsumerNoticesUseCase(Notices(), Contributor.OfTheTeam).HandleAsync(new ReadConsumerNoticesQuery(new TeamSpaceId(team)), Token);

    private FileSystemTeamSubscriptions Subscriptions() => new(teamSpaces.FullName);

    private FileConsumerNotices Notices() => new(decisions.FullName);

    private VersionComparisonViewModel Comparison() => Assert.Single(opened!.Comparisons);

    private static ApiChangeViewModel OnlyChange(ApiChangesViewModel page) => Assert.Single(Assert.Single(Assert.Single(page.Comparisons).Operations).Changes);

    private static string Verdict(ApiChangeViewModel change) => change.Verdict switch
    {
        "breaking" => "cassant",
        "risky" => "risqué",
        _ => change.Verdict,
    };

    /// <summary>The change in the words of the page.</summary>
    private static string Described(ApiChangeViewModel change) => Said(ChangesContextWords.Change(change));

    private static string Said(Phrase phrase) => new MessagesOperationContextWording().Said(phrase, Language.French);

    private static string Reference(string name) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "GraphQlChanges", "reference", $"{Api}-{name}.graphql"));
}
