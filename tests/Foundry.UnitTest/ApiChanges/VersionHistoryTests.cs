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

    // Seen in force, then retired: 2.3.0 is served again. The last of the refusal stays the version in force.
    [Fact]
    public void A_version_that_was_in_force_stays_known_once_an_older_one_is_in_force_again()
    {
        var history = History("2.3.0", ["2.2.0", "2.3.0", "3.0.0"], Merged("2.2.0", "2.3.0", 1), Merged("2.3.0", "3.0.0", 5));

        Assert.Equal(["2.2.0", "3.0.0", "2.3.0"], Known(history));
        Assert.Equal((true, false), (Since(history, "3.0.0").HasGoneBack(), Since(history, "3.0.0").IsWhole()));
        Assert.Equal((false, true), (Since(history, "2.3.0").HasGoneBack(), Since(history, "2.3.0").IsWhole()));
        Assert.Empty(Steps(history, "3.0.0"));
        Assert.Empty(Steps(history, "2.3.0"));
        Assert.Equal(["2.2.0 → 2.3.0"], Steps(history, "2.2.0"));
        Assert.Empty(Since(history, "2.3.0").Ahead());
    }

    // 3.0.0 was retired, then 2.3.0 fixed: the way from 2.3.0 does not go through 3.0.0.
    [Fact]
    public void A_version_retired_is_no_step_to_the_fix_that_followed_it()
    {
        var history = History("2.3.1", ["3.0.0", "2.3.0", "2.3.1"], Merged("2.3.0", "3.0.0", 1), Merged("2.3.0", "2.3.1", 5));

        Assert.Equal(["2.3.0 → 2.3.1"], Steps(history, "2.3.0"));
        Assert.True(Since(history, "2.3.0").IsWhole());
    }

    // Names have no order of their own: the passes tell which was in force last (VersionsInForce).
    [Fact]
    public void Versions_written_as_names_follow_the_order_in_which_they_were_last_in_force()
    {
        var history = History("ete", ["automne", "ete"], Merged("ete", "automne", 1));

        Assert.Equal(["automne", "ete"], Known(history));
        Assert.Empty(Steps(history, "ete"));
        Assert.True(Since(history, "ete").IsWhole());
        Assert.Empty(Steps(history, "automne"));
        Assert.False(Since(history, "automne").IsWhole());
    }

    [Fact]
    public void A_version_written_as_a_name_and_merged_is_ahead_until_a_pass_sees_it_in_force()
    {
        var since = Since(History("ete", ["ete"], Merged("ete", "automne", 1)), "ete");

        Assert.Empty(since.Steps());
        Assert.Equal(["ete → automne"], since.Ahead().Select(Text));
    }

    [Fact]
    public void A_fix_of_an_older_major_is_neither_a_step_nor_ahead()
    {
        var merged = History("3.0.0", ["2.3.0", "3.0.0"], Merged("2.3.0", "3.0.0", 1), Merged("3.0.0", "2.3.1", 5));
        var proposed = History("3.0.0", ["2.3.0", "3.0.0"], Merged("2.3.0", "3.0.0", 1), Proposed("3.0.0", "2.3.1"));

        Assert.Equal(["2.3.0", "2.3.1", "3.0.0"], Known(merged));
        Assert.All(["3.0.0", "2.3.1"], version => Assert.Empty(Steps(merged, version)));
        Assert.All([merged, proposed], history =>
        {
            Assert.Equal(["2.3.0 → 3.0.0"], Steps(history, "2.3.0"));
            Assert.Empty(Since(history, "3.0.0").Ahead());
            Assert.True(Since(history, "3.0.0").IsWhole());
        });
    }

    // rc9 and rc10 have the same numbers: the order they came in force tells them apart, never their text.
    [Fact]
    public void Pre_releases_of_one_version_follow_the_order_in_which_they_came_in_force()
    {
        var history = History("3.0.0", ["3.0.0-rc9", "3.0.0-rc10", "3.0.0"], Merged("3.0.0-rc9", "3.0.0-rc10", 1), Merged("3.0.0-rc10", "3.0.0", 5));

        Assert.Equal(["3.0.0-rc9 → 3.0.0-rc10", "3.0.0-rc10 → 3.0.0"], Steps(history, "3.0.0-rc9"));
        Assert.Equal(["3.0.0-rc10 → 3.0.0"], Steps(history, "3.0.0-rc10"));
        Assert.True(Since(history, "3.0.0-rc9").IsWhole());
    }

    // A pull request proposes 3.0.0 again: the passes set its number apart, and it is still the version in force.
    [Fact]
    public void The_version_in_force_stays_known_while_a_pull_request_proposes_its_number_again()
    {
        var history = History("3.0.0", ["2.3.0", "3.0.0"], ["3.0.0"], Merged("2.3.0", "3.0.0", 1), Proposed("3.0.0", "3.0.0"));

        Assert.Equal(["2.3.0", "3.0.0"], Known(history));
        Assert.Equal(["2.3.0 → 3.0.0"], Steps(history, "2.3.0"));
    }

    // Before the passes remembered the versions in force, the comparison of the version served tells which one it was.
    [Fact]
    public void Without_memory_the_version_in_force_is_the_one_the_version_served_for_its_replays_was_compared_with() =>
        Assert.Equal(["2.3.0", "3.0.0"], Known(History("4.0.0", [], Merged("2.3.0", "3.0.0", 1), Proposed("3.0.0", "4.0.0"))));

    [Fact]
    public void The_passes_remember_last_the_version_in_force_an_older_one_in_force_again_included()
    {
        var seen = VersionsInForce.Of([Identity("ete"), Identity("automne")], []);
        var again = Catalogue("ete", [], []);

        Assert.Equal(["automne", "ete"], seen.SeenIn(again.Entries, again.Comparisons).Select(version => version.Version.Value));
    }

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
