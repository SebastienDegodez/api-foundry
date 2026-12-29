// Bindings of changes-page-guides.feature: the migration guide reviewed under each breaking change of the « Changements »
// page, and the Markdown of that page for an agent, at the use-case level (EP-003-S09, FR-201, FR-301, FR-304, NFR-03).
// The internal view is the document the last pass of the projection kept (KeptCatalogue): acme-orders v2.4.1 of
// orders-team and the comparison of the pull request n°7 proposing v3.0.0, its changes as diff.classifier v1 gives them.
// The reviews of the guides are kept by the in-memory journal of the migration guides (KeptReviews), the guide of a change
// named as Foundry names it (MigrationGuideId). The page (ReadApiChangesUseCase) is read as the entry point reads it, the
// clock of the instance fixed, then written in Markdown (WriteChangesContextUseCase) with the words of the French message
// file. The real routes are walked by Foundry.IntegrationTest (ChangesPageGuidesApiTest).
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;
using Foundry.Toolkit.Messages;
using Foundry.UnitTest.Catalogue;
using Foundry.UnitTest.MigrationGuides;
using Foundry.UnitTest.Authorization;
using Reqnroll;

namespace Foundry.UnitTest.ChangesPageGuides;

[Binding]
[Scope(Tag = "changes-page-guides")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class ChangesPageGuidesSteps
{
    private const string Day = @"(\d{4}-\d{2}-\d{2})";
    private static readonly MessageBundle French = MessageBundle.For(Language.French);
    private static readonly ApiName AcmeOrders = new("acme-orders");

    /// <summary>
    /// Each change of the comparison, by the name the domain examples give it, as diff.classifier v1 writes it, and the
    /// sentence the page writes of it in French.
    /// </summary>
    private static readonly Dictionary<string, (OperationChange Change, string Written)> Changes = new()
    {
        ["status perd la valeur PENDING"] = (Change("200", ["body", "status"], "enum-value", "PENDING", "removed", "breaking"), "PENDING retirée de l'énumération status de la réponse"),
        ["customerId devient obligatoire"] = (Change("request", ["body", "customerId"], "required", string.Empty, "added", "breaking"), "body.customerId devient requis"),
        ["nouvelle opération"] = (Change(string.Empty, [], "operation", string.Empty, "added", "compatible"), "opération ajoutée"),
    };

    private readonly KeptReviews reviews = new();
    private readonly InstanceClock clock = new();
    private ApiIdentity api = ApiIdentity.Of("acme-orders", "2.4.1");
    private TeamSpaceId owner = new("orders-team");
    private StalenessThreshold threshold = new(TimeSpan.FromDays(7));
    private VersionComparison? comparison;
    private ApiChangesViewModel? page;
    private string? markdown;

    [Given(@"^(\S+) v(\S+) d'(\S+), en vigueur$")]
    public void AnApiInForce(string name, string version, string team)
    {
        api = ApiIdentity.Of(name, version);
        owner = new TeamSpaceId(team);
    }

    [Given(@"^le seuil d'ancienneté de l'instance est de (\d+) jours$")]
    public void TheStalenessThreshold(int days) => threshold = new StalenessThreshold(TimeSpan.FromDays(days));

    [Given(@"^la PR n°(\d+) de « ([^»]+) » propose (\S+) v(\S+), comparée le " + Day + @" à (\d{2}:\d{2}), avec ces changements :$")]
    public void APullRequestProposes(int number, string repository, string name, string version, string day, string time, DataTable changes)
    {
        Assert.Equal(AcmeOrders.Value, name);
        var operations = changes.Rows.Select(row =>
        {
            var change = Changes[row["changement"]].Change;
            Assert.Equal(row["classement"] == "cassant", change.IsBreaking());
            return new ChangedOperation(new OperationName(new OperationKey(row["clé"]), new OperationId(row["opération"])), new OperationChanges([change]));
        });
        comparison = new VersionComparison(
            new ComparisonSubject(AcmeOrders, new ProposingPullRequest(
                new PullRequestKey(new RepositoryName(Forge.GitHub, repository), new PullRequestNumber(number)),
                new PullRequestHead(new Uri($"https://github.com/{repository}/pull/{number}"), new CommitId("c0ffee1")))),
            new ComparisonOutcome(
                new ComparisonBasis(new ComparedVersions(api.Version, new ApiVersion(version)),
                    new ComparisonPrint(new OperationsPrint("sha256:2.4.1"), new OperationsPrint("sha256:3.0.0"))),
                new ComparisonFindings(ComparisonState.ProposedAt(At(day, time)), ChangedOperations.Of(operations))));
    }

    [Given(@"^le guide de « ([^»]+) » est encore en revue chez (\S+)$")]
    public async Task TheGuideIsStillInReview(string change, string team)
    {
        Assert.Equal(owner.Value, team);
        Assert.Null((await reviews.ReadAsync(AcmeOrders, CancellationToken.None)).Of(GuideIdOf(change)));
    }

    [Given(@"^le guide « ([^»]+) » de « ([^»]+) », tiré de l'exemple vérifié « ([^»]+) », est publié par (\S+) le " + Day + " avec ces appels :$")]
    public Task TheGuideIsPublished(string explanation, string change, string example, string team, string day, DataTable calls)
    {
        // The table is read in its two columns, its first line included: the call before, then the call after.
        var call = new[] { calls.Header.ToArray() }.Concat(calls.Rows.Select(row => row.Values.ToArray())).ToDictionary(row => row[0], row => row[1]);
        var published = new PublishedGuide(new GuideExplanation(explanation), new MigrationCalls(new GuideExample(example, new GuideValues(false, ["contract"])), new CallPair(call["avant"], call["après"])));
        return reviews.RecordAsync(AcmeOrders,
            new MigrationGuideReview(GuideIdOf(change), new GuideVerdict(new GuideReviewer(new TeamSpaceId(team), At(day, "10:00")), published)),
            CancellationToken.None);
    }

    [When(@"^Karim ouvre la page « Changements » d'acme-orders le " + Day + "$")]
    public async Task KarimOpensTheChangesPage(string day) => page = await PageOnAsync(day);

    [When(@"^l'agent de Karim lit le Markdown de la page « Changements » d'acme-orders le " + Day + "$")]
    public async Task TheAgentReadsTheMarkdown(string day)
    {
        page = await PageOnAsync(day);
        markdown = new WriteChangesContextUseCase(new MessagesOperationContextWording()).Handle(new WriteChangesContextQuery(AcmeOrders, page, Language.French));
    }

    [Then(@"^sous « ([^»]+) », le guide « ([^»]+) » montre l'avant \(v(\S+)\) « (.+) » et l'après \(v(\S+)\) « (.+) »$")]
    public void TheGuideShowsItsCalls(string change, string explanation, string current, string before, string proposed, string after)
    {
        var guide = PublishedGuideOf(change);
        Assert.Equal(explanation, guide.Explanation);
        var comparison = Assert.Single(page!.Comparisons);
        Assert.Equal((current, proposed), (comparison.CurrentVersion, comparison.ProposedVersion));
        Assert.Equal((before, after), (guide.Calls?.Before, guide.Calls?.After));
    }

    [Then(@"^la mention « ([^»]+) » accompagne le guide de « ([^»]+) »$")]
    public void TheReviewAccompaniesTheGuide(string reviewed, string change) =>
        Assert.Equal(reviewed, ReviewedText(PublishedGuideOf(change)));

    [Then(@"^la page montre « ([^»]+) » sous « ([^»]+) »$")]
    public void ThePageShowsUnder(string unpublished, string change)
    {
        var guide = Assert.IsType<ChangeGuideViewModel>(ChangeOf(change).Guide);
        Assert.False(guide.Published);
        Assert.Equal(unpublished, French.Text("ui.migrationGuides.unpublished"));
    }

    [Then(@"^aucun avant / après ni aucune mention « relu » n'est affiché pour « ([^»]+) »$")]
    public void NoCallNorReviewIsShownFor(string change)
    {
        var guide = Assert.IsType<ChangeGuideViewModel>(ChangeOf(change).Guide);
        Assert.Equal((null, null, null, null, false), (guide.Explanation, guide.Calls, guide.ReviewedBy, guide.ReviewedAt, guide.Stale));
    }

    [Then(@"^aucun guide ni signalement « ([^»]+) » n'apparaît sous « ([^»]+) »$")]
    public void NoGuideNorSignalUnder(string unpublished, string change)
    {
        Assert.Equal(unpublished, French.Text("ui.migrationGuides.unpublished"));
        Assert.NotNull(ChangeOf("status perd la valeur PENDING").Guide);
        Assert.Null(ChangeOf(change).Guide);
    }

    [Then(@"^la date de relecture " + Day + @" est affichée sous « ([^»]+) »$")]
    public void TheReviewDateIsShown(string day, string change) =>
        Assert.Equal(day, PublishedGuideOf(change).ReviewedAt?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

    [Then(@"^le guide de « ([^»]+) » est signalé comme ancien$")]
    public void TheGuideIsStale(string change) => Assert.True(PublishedGuideOf(change).Stale);

    [Then(@"^il y trouve les mêmes trois changements que la page, avec le même classement cassant ou compatible$")]
    public void TheMarkdownHoldsTheSameChanges()
    {
        var shown = page!.Comparisons.SelectMany(comparison => comparison.Operations).SelectMany(operation => operation.Changes).ToList();
        Assert.Equal(3, shown.Count);
        foreach (var (name, (_, written)) in Changes)
        {
            var verdict = French.Text("ui.changes.verdict." + ChangeOf(name).Verdict);
            Assert.Contains($"```text\nChangement : {written}\n```\n\nClassement : {verdict}\n", markdown, StringComparison.Ordinal);
        }
    }

    [Then(@"^il y trouve le guide « ([^»]+) » avec son avant / après et « ([^»]+) », comme sur la page$")]
    public void TheMarkdownHoldsTheGuide(string explanation, string reviewed)
    {
        var guide = PublishedGuideOf("status perd la valeur PENDING");
        Assert.Equal((explanation, reviewed), (guide.Explanation, ReviewedText(guide)));
        Assert.Contains($"Guide de migration :\n\n```text\n{explanation}\n```\n", markdown, StringComparison.Ordinal);
        Assert.Contains($"Avant (v2.4.1) :\n\n```csharp\n{guide.Calls!.Before}\n```\n", markdown, StringComparison.Ordinal);
        Assert.Contains($"Après (v3.0.0) :\n\n```csharp\n{guide.Calls.After}\n```\n", markdown, StringComparison.Ordinal);
        Assert.Contains($"\n{reviewed}\n", markdown, StringComparison.Ordinal);
    }

    [Then(@"^il y trouve « ([^»]+) » sous « ([^»]+) », comme sur la page$")]
    public void TheMarkdownSaysUnpublishedUnder(string unpublished, string change)
    {
        Assert.False(ChangeOf(change).Guide?.Published);
        var verdict = French.Text("ui.changes.verdict.breaking");
        Assert.Contains($"```text\nChangement : {Changes[change].Written}\n```\n\nClassement : {verdict}\n\n{unpublished}\n", markdown, StringComparison.Ordinal);
    }

    private async Task<ApiChangesViewModel> PageOnAsync(string day)
    {
        clock.Now = At(day, "09:00");
        return await new ReadApiChangesUseCase(Catalogue(), new KeptRequests(), reviews, new CatalogueFreshness(threshold, clock), SignedInUser.MemberOf())
            .HandleAsync(new ReadApiChangesQuery(AcmeOrders), CancellationToken.None);
    }

    /// <summary>The document of the last pass: acme-orders of orders-team, and the comparison of the pull request.</summary>
    private KeptCatalogue Catalogue() => new(InternalCatalogue.Of(
        CatalogueEntries.Of([new CatalogueEntry(new ServedApi(api, ApiProtocol.Rest), new ApiImport(ApiOwner.Of([owner]), new ImportDate(new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero))))], []),
        new CataloguePass(comparison!.ComparedAt(), VersionComparisons.Of([comparison]))));

    /// <summary>The identifier Foundry gives the guide of this change of the comparison.</summary>
    private MigrationGuideId GuideIdOf(string change)
    {
        var changed = comparison!.Outcome.Findings.Operations.Single(operation => operation.Changes.Contains(Changes[change].Change));
        return MigrationGuideId.Of(comparison, new NamedChange(changed.Name, Changes[change].Change));
    }

    private ApiChangeViewModel ChangeOf(string change)
    {
        var (place, facet) = Changes[change].Change.Site;
        return Assert.Single(page!.Comparisons.SelectMany(comparison => comparison.Operations).SelectMany(operation => operation.Changes),
            shown => shown.Kind == facet.Kind.Text && shown.Location.SequenceEqual(place.Location));
    }

    private ChangeGuideViewModel PublishedGuideOf(string change)
    {
        var guide = Assert.IsType<ChangeGuideViewModel>(ChangeOf(change).Guide);
        Assert.True(guide.Published);
        return guide;
    }

    private static string ReviewedText(ChangeGuideViewModel guide) =>
        French.Text("ui.migrationGuides.reviewed", guide.ReviewedBy ?? string.Empty, guide.ReviewedAt?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty);

    private static OperationChange Change(string part, string[] location, string kind, string value, string sign, string verdict) => new(
        new ChangeSite(new ChangePlace(new MessagePart(part), [.. location]), new ChangeFacet(new ChangeKind(kind), new ChangeValue(value))),
        new ChangeJudgement(new ChangeSign(sign), new ChangeVerdict(verdict)));

    private static DateTimeOffset At(string day, string time) =>
        DateTimeOffset.ParseExact(day + "T" + time + "Z", "yyyy-MM-dd'T'HH:mm'Z'", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
}
