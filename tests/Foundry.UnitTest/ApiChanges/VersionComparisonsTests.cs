using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ApiChanges;

/// <summary>
/// The rules of the comparisons a pass keeps that no scenario reaches (FR-301, NFR-03): a shape in force that changes
/// makes a new comparison dated by the pass; a pull request whose outcome the forge cannot tell leaves its comparisons as
/// they are (a repository whose forge does not answer: <see cref="ProposedVersionPassTests"/>); a classification
/// <c>diff.classifier v1</c> could not make is marked unavailable, without any change; a pull request whose head did not
/// move keeps its comparisons unread only while none of the shapes in force they compared changed; a merged comparison is
/// kept without asking its end again; the breaking changes of every operation add up; the comparisons are listed the most
/// recent first, then by API, repository and number of pull request.
/// </summary>
public sealed class VersionComparisonsTests
{
    private static readonly ApiName AcmePayments = new("acme-payments");
    private static readonly RepositoryName PaymentsContracts = new(Forge.GitHub, "acme/payments-contracts");
    private static readonly PullRequestHead Head = new(new Uri("https://github.com/acme/payments-contracts/pull/42"), new CommitId("a1b2c3d"));
    private static readonly ProposingPullRequest Proposing = new(new PullRequestKey(PaymentsContracts, new PullRequestNumber(42)), Head);
    private static readonly OperationsPrint Proposed = new("proposed");
    private static readonly DateTimeOffset FirstPass = new(2026, 12, 9, 9, 50, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset NextPass = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);
    private static readonly ComparisonPrint Print = new(new OperationsPrint("in-force"), Proposed);
    private static readonly VersionComparison Compared = Comparison(new ComparisonPrint(new OperationsPrint("in-force"), Proposed), FirstPass);
    private static readonly VersionComparisons Previous = VersionComparisons.Of([Compared]);
    private static readonly ChangedOperation RefundsCreate = new(new OperationName(new OperationKey("POST /refunds"), null), new OperationChanges([]));

    [Fact]
    public void A_version_with_the_shape_in_force_is_decided_to_propose_nothing_whatever_was_kept()
    {
        var decision = Previous.ProposedBy(Proposing.Key).Decide(AcmePayments, new ComparisonPrint(Proposed, Proposed), Head);

        Assert.False(decision.ToCompare);
        Assert.Null(decision.Kept);
    }

    [Fact]
    public void A_version_a_comparison_made_stands_for_is_decided_kept_with_its_date_read_at_the_new_head()
    {
        var pushed = new PullRequestHead(Head.Address, new CommitId("e4f5a6b"));

        var decision = Previous.ProposedBy(Proposing.Key).Decide(AcmePayments, Print, pushed);

        Assert.False(decision.ToCompare);
        Assert.Equal(Compared.MovedTo(pushed), decision.Kept);
    }

    [Fact]
    public void A_version_no_comparison_made_stands_for_is_decided_to_compare()
    {
        var decision = Previous.ProposedBy(Proposing.Key).Decide(AcmePayments, new ComparisonPrint(new OperationsPrint("in-force-reimported"), Proposed), Head);

        Assert.True(decision.ToCompare);
        Assert.Null(decision.Kept);
    }

    [Fact]
    public void A_version_of_another_API_than_the_one_compared_is_decided_to_compare()
    {
        Assert.True(Previous.ProposedBy(Proposing.Key).Decide(new ApiName("geo-referential"), Print, Head).ToCompare);
    }

    [Fact]
    public void A_pull_request_whose_outcome_the_forge_cannot_tell_keeps_its_comparisons()
    {
        Assert.Equal([Compared], Previous.NoLongerOpenOn(PaymentsContracts, [], _ => PullRequestEnd.Unknown));
    }

    [Theory]
    [InlineData("unavailable", true, 0)]
    [InlineData("breaking", false, 1)]
    public void Only_a_classification_the_algorithm_made_keeps_its_changes(string compatibility, bool unavailable, int operations)
    {
        var changes = ChangedOperations.ClassifiedBy(
            new Classification(compatibility),
            () => [new ComparedChange(new OperationKey("POST /refunds"), Breaking())],
            []);

        Assert.Equal(unavailable, changes.Unavailable);
        Assert.Equal(operations, changes.Count());
    }

    [Fact]
    public void A_pull_request_at_the_same_head_keeps_its_comparisons_unread_only_while_no_shape_in_force_they_compared_changed()
    {
        var geo = new ApiName("geo-referential");
        var previous = VersionComparisons.Of([Compared, Comparison(geo, Proposing, new ComparisonPrint(new OperationsPrint("geo-in-force"), Proposed), FirstPass)]);
        Func<ApiName, OperationsPrint?> asCompared = api => new OperationsPrint(api == geo ? "geo-in-force" : "in-force");
        Func<ApiName, OperationsPrint?> geoReimported = api => new OperationsPrint(api == geo ? "geo-reimported" : "in-force");

        Assert.Equal(previous, previous.UnchangedFor(Proposing.Key, Head.Commit, asCompared));
        Assert.Null(previous.UnchangedFor(Proposing.Key, Head.Commit, geoReimported));
    }

    [Fact]
    public void A_merged_comparison_is_kept_as_it_is_without_asking_its_end_again()
    {
        var merged = Compared.MergedOn(NextPass);

        Assert.Equal([merged], VersionComparisons.Of([merged]).NoLongerOpenOn(PaymentsContracts, [], _ => PullRequestEnd.Closed));
    }

    [Fact]
    public void A_merged_comparison_is_set_apart_once_replaced_and_no_other()
    {
        var merged = Breaks(FirstPass).MergedOn(NextPass);
        var next = Comparison(Print, NextPass);
        var geo = Comparison(new ApiName("geo-referential"), Proposing, Print, FirstPass).MergedOn(NextPass);

        var kept = VersionComparisons.KeptOf([merged, geo, Compared, next], VersionComparisons.None);

        // One never merged, or still the last of its API, is not replaced.
        Assert.Equal([merged], kept.Replaced);
        Assert.Equal(3, kept.Count());
        Assert.DoesNotContain(merged, kept);
        // The next pass keeps it set apart, and the comparison that replaced it in its turn, the most recent first.
        var later = Breaks(NextPass).MergedOn(NextPass);
        Assert.Equal([later, merged], VersionComparisons.KeptOf([later, Comparison(Print, NextPass.AddDays(1))], kept).Replaced);
        Assert.Empty(kept.Except(new HashSet<ApiName> { AcmePayments }).Replaced);
        Assert.Equal([merged], kept.Except(new HashSet<ApiName> { new("geo-referential") }).Replaced);
    }

    // FR-305: the calendar and the count of the teams migrated read the change of version, whatever rewrites the version since.
    [Fact]
    public void A_merged_change_of_version_stays_while_the_version_in_force_is_only_written_again()
    {
        var merged = Between("1.0", "2.0", FirstPass).MergedOn(NextPass);
        var rewritten = Between("2.0", "2.0", NextPass);

        var kept = VersionComparisons.KeptOf([merged, rewritten], VersionComparisons.None);

        Assert.Equal([rewritten, merged], kept);
        Assert.Equal([merged], kept.Latest());
        Assert.Empty(kept.Replaced);
        // Another version ends it, and a second rewriting replaces the first one alone.
        var again = Between("2.0", "2.0", NextPass.AddDays(1));
        var next = VersionComparisons.KeptOf([merged, rewritten.MergedOn(NextPass), again], kept);
        Assert.Equal([again, merged], next);
        Assert.Equal([rewritten.MergedOn(NextPass)], next.Replaced);
        Assert.Equal([merged], VersionComparisons.KeptOf([merged, Between("2.0", "3.0", NextPass)], kept).Replaced);
    }

    [Fact]
    public void The_ten_most_recent_replaced_comparisons_of_each_API_are_kept()
    {
        var replaced = Enumerable.Range(0, 11).Select(day => Breaks(FirstPass.AddDays(day)).MergedOn(NextPass.AddDays(day))).ToList();
        var geo = Breaks(FirstPass, "geo-referential");

        var kept = VersionComparisons.None.Replacing([.. replaced, geo]);

        Assert.Empty(kept);
        Assert.Equal([.. replaced.Skip(1).Reverse(), geo], kept.Replaced);
    }

    [Fact]
    public void The_breaking_changes_of_every_operation_add_up()
    {
        var refundsGet = new ChangedOperation(new OperationName(new OperationKey("GET /refunds/{refundId}"), null), new OperationChanges([Breaking()]));
        var refundsCreate = RefundsCreate with { Changes = new OperationChanges([Breaking()]) };

        Assert.Equal(2, ChangedOperations.Of([refundsCreate, refundsGet]).Breaking());
    }

    [Fact]
    public void The_comparisons_are_listed_the_most_recent_first_then_by_API_repository_and_number_of_pull_request()
    {
        var billing = new ApiName("acme-billing");
        var aContracts = new RepositoryName(Forge.GitHub, "acme/a-contracts");
        var latest = Comparison(AcmePayments, Pull(PaymentsContracts, 57), Print, NextPass);
        var ofBilling = Comparison(billing, Pull(PaymentsContracts, 42), Print, FirstPass);
        var onAContracts = Comparison(AcmePayments, Pull(aContracts, 99), Print, FirstPass);
        var number42 = Comparison(AcmePayments, Pull(PaymentsContracts, 42), Print, FirstPass);
        var number57 = Comparison(AcmePayments, Pull(PaymentsContracts, 57), Print, FirstPass);

        Assert.Equal(
            [latest, ofBilling, onAContracts, number42, number57],
            VersionComparisons.Of([number57, number42, onAContracts, ofBilling, latest]));
    }

    private static ProposingPullRequest Pull(RepositoryName repository, int number) => new(new PullRequestKey(repository, new PullRequestNumber(number)), Head);

    private static OperationChange Breaking() => new(
        new ChangeSite(new ChangePlace(new MessagePart("request"), ["body", "currency"]), new ChangeFacet(new ChangeKind("property"), new ChangeValue(string.Empty))),
        new ChangeJudgement(new ChangeSign("added"), new ChangeVerdict("breaking")));

    /// <summary>A comparison of this API that breaks a consumer.</summary>
    private static VersionComparison Breaks(DateTimeOffset comparedAt, string api = "acme-payments") =>
        Comparison(new ApiName(api), Proposing, Print, comparedAt) is var made
            ? made with { Outcome = made.Outcome with { Findings = made.Outcome.Findings with { Operations = ChangedOperations.Of([new ChangedOperation(RefundsCreate.Name, new OperationChanges([Breaking()]))]) } } }
            : made;

    private static VersionComparison Between(string current, string proposed, DateTimeOffset comparedAt) =>
        Comparison(Print, comparedAt) is var made
            ? made with { Outcome = made.Outcome with { Basis = made.Outcome.Basis with { Versions = new ComparedVersions(new ApiVersion(current), new ApiVersion(proposed)) } } }
            : made;

    private static VersionComparison Comparison(ComparisonPrint print, DateTimeOffset comparedAt) => Comparison(AcmePayments, Proposing, print, comparedAt);

    private static VersionComparison Comparison(ApiName api, ProposingPullRequest pullRequest, ComparisonPrint print, DateTimeOffset comparedAt) => new(
        new ComparisonSubject(api, pullRequest),
        new ComparisonOutcome(
            new ComparisonBasis(new ComparedVersions(new ApiVersion("2.4.1"), new ApiVersion("3.0.0")), print),
            new ComparisonFindings(ComparisonState.ProposedAt(comparedAt), ChangedOperations.Of([]))));
}
