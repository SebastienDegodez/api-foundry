// Bindings of catalogue-breaking-changes.feature: the « changement cassant » badge of a card and the sentence of each line
// of the « Changements récents » panel, at the use-case level (EP-001-S21, FR-301). The catalogue verified is the document
// the last pass of the projection kept, with the comparisons of the versions proposed it kept, seeded in the in-memory
// store of the catalogue (KeptCatalogue); a person reads it (ReadCatalogueUseCase). Foundry chooses the change the
// sentence says: the steps read its answer as it is, the page writes it with the words of the « Changements » page.
using System.Diagnostics.CodeAnalysis;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.Authorization;
using Reqnroll;

namespace Foundry.UnitTest.Catalogue;

[Binding]
[Scope(Tag = "catalogue-breaking-changes")]
[SuppressMessage("Performance", "CA1822", Justification = "Reqnroll binds instance methods")]
public sealed class CatalogueBreakingChangesSteps
{
    private const string Badge = "changement cassant";
    private static readonly DateTimeOffset ComparedAt = PassClock.Now - TimeSpan.FromHours(1);

    private readonly List<CatalogueEntry> entries = [];
    private readonly List<VersionComparison> comparisons = [];
    private readonly List<ChangedOperation> changes = [];
    private CatalogueViewModel? opened;

    [Given(@"^(\S+) v(\S+), (?:de |d')(\S+), dont la v(\S+) est proposée avec (\d+) changements? cassants?$")]
    public void AVersionProposedWithBreakingChanges(string name, string version, string team, string proposed, int breaking) =>
        Proposed(name, version, team, proposed, Breaking(breaking), merged: false);

    [Given(@"^(\S+) v(\S+), (?:de |d')(\S+), dont la v(\S+) est proposée sans changement cassant$")]
    public void AVersionProposedWithoutBreakingChange(string name, string version, string team, string proposed) =>
        Proposed(name, version, team, proposed, [Change("GET /orders/{id}", "response", "eta", "property", string.Empty, "added", "compatible")], merged: false);

    [Given(@"^(\S+) v(\S+), (?:de |d')(\S+), sans version proposée$")]
    public void AnApiWithoutVersionProposed(string name, string version, string team) => entries.Add(Entry(name, version, team));

    [Given(@"^(\S+) v(\S+), (?:de |d')(\S+), dont la v(\S+) proposée avec (\d+) changements? cassants? a été fusionnée$")]
    public void AVersionMergedWithBreakingChanges(string name, string version, string team, string proposed, int breaking) =>
        Proposed(name, version, team, proposed, Breaking(breaking), merged: true);

    /// <summary>The changes of the version proposed, in the order <c>diff.classifier v1</c> gave them, each of its operation.</summary>
    [Given(@"^(\S+) v(\S+), (?:de |d')(\S+), dont la v(\S+) est proposée avec ces changements :$")]
    public void AVersionProposedWithTheseChanges(string name, string version, string team, string proposed, DataTable table)
    {
        changes.AddRange(table.Rows.Select(row => Change(row["opération"], row["partie"], row["champ"], row["genre"], row["valeur"], row["sens"], row["verdict"])));
        Proposed(name, version, team, proposed, changes, merged: false);
    }

    [When(@"^Karim ouvre le catalogue$")]
    public async Task KarimOpensTheCatalogue()
    {
        var store = new KeptCatalogue(InternalCatalogue.Of(
            CatalogueEntries.Of(entries, []), new CataloguePass(PassClock.Now, VersionComparisons.Of(comparisons))));
        opened = await new ReadCatalogueUseCase(store, new NoKeptOperations(), new StalenessThreshold(TimeSpan.FromDays(7)), new InstanceClock(), SignedInUser.MemberOf("checkout-team"))
            .HandleAsync(new ReadCatalogueQuery(CatalogueScopeChoice.All, null), TestContext.Current.CancellationToken);
    }

    [Then(@"^seule la carte d'(\S+) porte « " + Badge + " »$")]
    public void OnlyThisCardCarriesTheBadge(string name)
    {
        Assert.True(Opened().Apis.Count > 0);
        Assert.Equal([name], Opened().Apis.Where(api => api.Breaking).Select(api => api.Api.Name.Value));
    }

    /// <summary>The sentence of the line, read back as the change of the table it says, and the changes it leaves unsaid.</summary>
    [Then(@"^la ligne d'(\S+) du panneau « Changements récents » dit le (\d+)(?:er|e) changement, et (\d+) autres changements$")]
    public void TheLineSaysTheChange(string name, int rank, int others)
    {
        var line = Assert.Single(Opened().RecentChanges, change => change.Api.Value == name);
        var said = changes.SelectMany(operation => operation.Changes).ElementAt(rank - 1);
        Assert.Equal((ApiChangeViewModel.Of(said), others), (line.Headline, line.OtherChanges));
    }

    private void Proposed(string name, string version, string team, string proposed, IEnumerable<ChangedOperation> changed, bool merged)
    {
        entries.Add(Entry(name, version, team));
        var comparison = new VersionComparison(
            new ComparisonSubject(new ApiName(name), new ProposingPullRequest(
                new PullRequestKey(new RepositoryName(Forge.GitHub, team + "/" + name), new PullRequestNumber(7)),
                new PullRequestHead(new Uri($"https://github.com/{team}/{name}/pull/7"), new CommitId("a1b2c3d")))),
            new ComparisonOutcome(
                new ComparisonBasis(new ComparedVersions(new ApiVersion(version), new ApiVersion(proposed)),
                    new ComparisonPrint(new OperationsPrint("print-" + version), new OperationsPrint("print-" + proposed))),
                new ComparisonFindings(ComparisonState.ProposedAt(ComparedAt), ChangedOperations.Of(changed))));
        comparisons.Add(merged ? comparison.MergedOn(ComparedAt + TimeSpan.FromMinutes(20)) : comparison);
    }

    private CatalogueViewModel Opened() => opened ?? throw new InvalidOperationException("the catalogue has not been opened");

    private static CatalogueEntry Entry(string name, string version, string team) =>
        new(new ServedApi(ApiIdentity.Of(name, version), ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId(team)]), new ImportDate(null)));

    /// <summary>That many breaking changes of GET /orders/{id}: a value removed from the enum of status in the answer.</summary>
    private static IEnumerable<ChangedOperation> Breaking(int breaking) =>
        Enumerable.Range(1, breaking).Select(rank => Change("GET /orders/{id}", "response", "status", "enum-value", "PENDING-" + rank, "removed", "breaking"));

    /// <summary>One change of an operation, as <c>diff.classifier v1</c> gives it: its part, its field, its kind, its value, its sign and its verdict.</summary>
    private static ChangedOperation Change(string operation, string part, string field, string kind, string value, string sign, string verdict) => new(
        new OperationName(new OperationKey(operation), null),
        new OperationChanges([new OperationChange(
            new ChangeSite(new ChangePlace(new MessagePart(part), ["body", field]), new ChangeFacet(new ChangeKind(kind), new ChangeValue(value))),
            new ChangeJudgement(new ChangeSign(sign), new ChangeVerdict(verdict)))]));
}
