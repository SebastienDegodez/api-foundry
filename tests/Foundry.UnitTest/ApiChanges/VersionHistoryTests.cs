using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ApiChanges;

/// <summary>
/// What Foundry knows of the past of an API beyond the scenarios of get_changes (FR-301): which versions were in force and in
/// what order, how a reader may write one, and which comparisons lead from a version to the one in force.
/// </summary>
public sealed class VersionHistoryTests
{
    private const string Api = "acme-payments";
    private static readonly DateTimeOffset Pass = new(2026, 12, 20, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Versions_written_as_numbers_follow_their_numbers_and_the_one_in_force_is_last()
    {
        var history = History("2.10.0", ["2.10.0", "2.9.0", "2.3.0"]);

        Assert.Equal(["2.3.0", "2.9.0", "2.10.0"], Known(history));
        Assert.Equal("2.10.0", history.Versions.InForce?.Value);
    }

    [Fact]
    public void Versions_not_all_written_as_numbers_follow_the_merges_that_brought_them()
    {
        var history = History("printemps", ["ete", "automne", "printemps"], Merged("ete", "automne", 1), Merged("automne", "printemps", 5));

        Assert.Equal(["ete", "automne", "printemps"], Known(history));
        Assert.Equal(["automne → printemps"], Steps(history, "automne"));
    }

    // A document kept before the versions seen in force were remembered (FR-405) names them by its comparisons alone.
    [Fact]
    public void The_versions_compared_are_known_when_no_pass_remembered_them() =>
        Assert.Equal(["2.3.0", "3.0.0"], Known(History("3.0.0", [], Merged("2.3.0", "3.0.0", 1), Proposed("3.0.0", "4.0.0"))));

    // Microcks holds 4.0.0 for the replays of its pull request: it is the most recent it serves, and it is not in force.
    [Fact]
    public void A_version_served_for_the_replays_of_its_pull_request_is_neither_known_nor_in_force()
    {
        var byComparison = History("4.0.0", ["2.3.0", "3.0.0"], Merged("2.3.0", "3.0.0", 1), Proposed("3.0.0", "4.0.0"));
        var byMemory = History("4.0.0", ["2.3.0", "3.0.0"], ["4.0.0"], Merged("2.3.0", "3.0.0", 1));

        Assert.All([byComparison, byMemory], history =>
        {
            Assert.Equal(["2.3.0", "3.0.0"], Known(history));
            Assert.Equal(["2.3.0 → 3.0.0"], Steps(history, "2.3.0"));
            Assert.True(Since(history, "2.3.0").IsWhole());
        });
    }

    [Fact]
    public void A_version_ranked_after_the_one_in_force_is_not_known() =>
        Assert.Equal(["2.3.0", "3.0.0"], Known(History("3.0.0", ["2.3.0", "3.0.0", "4.0.0"])));

    [Fact]
    public void An_API_no_version_of_which_was_in_force_or_that_the_catalogue_does_not_hold_has_no_history()
    {
        Assert.Null(Catalogue("1.0.0", [], ["1.0.0"]).HistoryOf(new ApiName(Api)));
        Assert.Null(Catalogue("1.0.0", [], []).HistoryOf(new ApiName("acme-fantome")));
    }

    // Merged, and not yet imported by Microcks: nothing changed for a consumer so far.
    [Fact]
    public void A_version_merged_that_is_not_in_force_yet_is_ahead_and_changes_nothing()
    {
        var since = Since(History("2.3.0", ["2.3.0"], Merged("2.3.0", "3.0.0", 1)), "2.3.0");

        Assert.Empty(since.Steps());
        Assert.True(since.IsWhole());
        Assert.Equal(["2.3.0 → 3.0.0"], since.Ahead().Select(Text));
    }

    // Two pull requests merged under one number, or one that forgot to raise it: the contract in force did change.
    [Fact]
    public void A_pull_request_merged_without_a_new_number_is_a_change_since_the_version_in_force()
    {
        var history = History("3.0.0", ["2.3.0", "3.0.0"], Merged("2.3.0", "3.0.0", 1), Merged("3.0.0", "3.0.0", 5));

        Assert.Equal(["3.0.0 → 3.0.0"], Steps(history, "3.0.0"));
        Assert.Equal(["2.3.0 → 3.0.0", "3.0.0 → 3.0.0"], Steps(history, "2.3.0"));
        Assert.Empty(Since(history, "2.3.0").Ahead());
    }

    [Fact]
    public void Steps_on_both_sides_of_a_comparison_no_longer_kept_are_given_and_the_path_is_said_broken()
    {
        var history = History("3.2.0", ["2.3.0", "3.0.0", "3.1.0", "3.2.0"], Merged("2.3.0", "3.0.0", 1), Merged("3.1.0", "3.2.0", 9));

        Assert.Equal(["2.3.0 → 3.0.0", "3.1.0 → 3.2.0"], Steps(history, "2.3.0"));
        Assert.False(Since(history, "2.3.0").IsWhole());
        Assert.True(Since(history, "3.1.0").IsWhole());
    }

    [Fact]
    public void A_step_that_started_before_the_version_asked_is_not_given() =>
        Assert.Empty(Steps(History("3.0.0", ["2.3.0", "3.0.0"], Merged("2.3.0", "3.0.0", 1)), "3.0.0"));

    [Theory]
    [InlineData("2.3.0", "2.3.0")]
    [InlineData(" v2.3.0\n", "2.3.0")]
    [InlineData("V2.3.0", "2.3.0")]
    [InlineData("v3.0.0", "v3.0.0")]
    [InlineData("3.0.0", "3.0.0")]
    [InlineData("4", "v4")]
    [InlineData("vv2.3.0", null)]
    [InlineData("2.3", null)]
    [InlineData("v", null)]
    [InlineData(" ", null)]
    [InlineData("", null)]
    public void A_version_is_found_as_written_or_but_for_its_spaces_and_its_v(string written, string? found) =>
        Assert.Equal(found, History("5.0.0", ["2.3.0", "3.0.0", "v3.0.0", "v4", "5.0.0"]).Versions.Written(written)?.Value);

    private static ChangesSince Since(VersionHistory history, string version) => history.Since(new ApiVersion(version));

    private static IEnumerable<string> Steps(VersionHistory history, string version) => Since(history, version).Steps().Select(Text);

    private static IEnumerable<string> Known(VersionHistory history) => history.Versions.Select(version => version.Value);

    private static string Text(VersionComparison comparison) => comparison.Versions().Current.Value + " → " + comparison.Versions().Proposed.Value;

    private static VersionHistory History(string served, string[] inForce, params VersionComparison[] comparisons) => History(served, inForce, [], comparisons);

    private static VersionHistory History(string served, string[] inForce, string[] onlyProposed, params VersionComparison[] comparisons) =>
        Catalogue(served, inForce, onlyProposed, comparisons).HistoryOf(new ApiName(Api)) ?? throw new InvalidOperationException("no history");

    /// <summary>The catalogue of a pass: the last merged comparison is on the page unless a version is proposed since, the others were replaced.</summary>
    private static InternalCatalogue Catalogue(string served, string[] inForce, string[] onlyProposed, params VersionComparison[] comparisons)
    {
        var latest = comparisons.MaxBy(comparison => comparison.ComparedAt());
        var kept = VersionComparisons.Of(comparisons.Where(comparison => comparison == latest)).Replacing(comparisons.Where(comparison => comparison != latest));
        return InternalCatalogue.Of(
            CatalogueEntries.Of([new CatalogueEntry(new ServedApi(ApiIdentity.Of(Api, served), ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(Pass)))], []),
            new CataloguePass(new CatalogueTimeline(Pass, VersionsInForce.Of(inForce.Select(Identity), onlyProposed.Select(Identity))), ProposedVersions.Of(kept)));
    }

    private static ApiIdentity Identity(string version) => ApiIdentity.Of(Api, version);

    private static VersionComparison Merged(string current, string proposed, int day) => Comparison(current, proposed, new ComparisonState(Day(day), Day(day + 1)));

    private static VersionComparison Proposed(string current, string proposed) => Comparison(current, proposed, ComparisonState.ProposedAt(Day(15)));

    private static DateTimeOffset Day(int day) => new(2026, 12, day, 8, 0, 0, TimeSpan.Zero);

    private static VersionComparison Comparison(string current, string proposed, ComparisonState state) => new(
        new ComparisonSubject(new ApiName(Api), new ProposingPullRequest(
            new PullRequestKey(new RepositoryName(Forge.GitHub, "acme/payments-contracts"), new PullRequestNumber(state.ComparedAt.Day)),
            new PullRequestHead(new Uri("https://github.com/acme/payments-contracts/pull/1"), new CommitId("c0ffee1")))),
        new ComparisonOutcome(
            new ComparisonBasis(new ComparedVersions(new ApiVersion(current), new ApiVersion(proposed)), new ComparisonPrint(new OperationsPrint("a" + current), new OperationsPrint("b" + proposed))),
            new ComparisonFindings(state, ChangedOperations.Of([new ChangedOperation(new OperationName(new OperationKey("DELETE /refunds"), null), new OperationChanges(
            [
                new OperationChange(new ChangeSite(new ChangePlace(new MessagePart(string.Empty), []), new ChangeFacet(new ChangeKind("operation"), new ChangeValue(string.Empty))),
                    new ChangeJudgement(new ChangeSign("removed"), new ChangeVerdict("breaking"))),
            ]))]))));
}
