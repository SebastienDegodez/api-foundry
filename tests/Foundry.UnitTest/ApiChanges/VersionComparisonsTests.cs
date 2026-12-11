using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ApiChanges;

/// <summary>
/// The rules of the comparisons a pass keeps that no scenario reaches (FR-301, NFR-03): a shape in force that changes
/// makes a new comparison dated by the pass; a repository whose forge does not answer, or a pull request whose outcome
/// the forge cannot tell, leaves its comparisons as they are; a classification <c>diff.classifier v1</c> could not make
/// is marked unavailable, without any change.
/// </summary>
public sealed class VersionComparisonsTests
{
    private static readonly ApiName AcmePayments = new("acme-payments");
    private static readonly RepositoryName PaymentsContracts = new(Forge.GitHub, "acme/payments-contracts");
    private static readonly PullRequestHead Head = new(new Uri("https://github.com/acme/payments-contracts/pull/42"), new CommitId("a1b2c3d"));
    private static readonly ProposingPullRequest Proposing = new(new PullRequestKey(PaymentsContracts, new PullRequestNumber(42)), Head);
    private static readonly ContractPrint Proposed = new("proposed");
    private static readonly DateTimeOffset FirstPass = new(2026, 12, 9, 9, 50, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset NextPass = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);
    private static readonly VersionComparison Compared = Comparison(new ComparisonPrint(new ContractPrint("in-force"), Proposed), FirstPass);
    private static readonly VersionComparisons Previous = VersionComparisons.Of([Compared]);
    private static readonly ChangedOperation RefundsCreate = new(new OperationName(new OperationKey("POST /refunds"), null), new OperationChanges([]));

    [Fact]
    public void A_shape_in_force_that_changed_makes_a_new_comparison_dated_by_the_pass()
    {
        var print = new ComparisonPrint(new ContractPrint("in-force-reimported"), Proposed);
        var recompared = Comparison(print, NextPass);

        Assert.Null(Previous.UnchangedFor(Proposing.Key, Head.Commit, _ => new ContractPrint("in-force-reimported")));
        Assert.Equal(recompared, Previous.ProposedBy(Proposing.Key).KeptOrComparedAgain(AcmePayments, print, Head, () => recompared));
    }

    [Fact]
    public void A_repository_that_does_not_answer_or_a_pull_request_whose_outcome_is_unknown_keeps_its_comparisons()
    {
        Assert.Equal([Compared], Previous.KeptWhileUnreachable(PaymentsContracts));
        Assert.Equal([Compared], Previous.NoLongerOpenOn(PaymentsContracts, [], _ => PullRequestEnd.Unknown));
    }

    [Theory]
    [InlineData("unavailable", true, 0)]
    [InlineData("breaking", false, 1)]
    public void A_classification_the_algorithm_could_not_make_is_unavailable_without_any_change(string compatibility, bool unavailable, int operations)
    {
        var changes = ChangedOperations.ClassifiedBy(new Classification(compatibility), () => [RefundsCreate]);

        Assert.Equal(unavailable, changes.Unavailable);
        Assert.Equal(operations, changes.Count());
    }

    private static VersionComparison Comparison(ComparisonPrint print, DateTimeOffset comparedAt) => new(
        new ComparisonSubject(AcmePayments, Proposing),
        new ComparisonOutcome(
            new ComparisonBasis(new ComparedVersions(new ApiVersion("2.4.1"), new ApiVersion("3.0.0")), print),
            new ComparisonFindings(ComparisonState.ProposedAt(comparedAt), ChangedOperations.Of([]))));
}
