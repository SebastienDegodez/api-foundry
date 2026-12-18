using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ReleaseCalendar;

/// <summary>A comparison of acme-payments the pull request n°42 of acme/payments-contracts proposes, without change: what the calendar reads of it is its versions.</summary>
internal static class ReleaseCalendarComparisons
{
    internal static VersionComparison Proposing(string current, string proposed) => new(
        new ComparisonSubject(new ApiName("acme-payments"), new ProposingPullRequest(
            new PullRequestKey(new RepositoryName(Forge.GitHub, "acme/payments-contracts"), new PullRequestNumber(42)),
            new PullRequestHead(new Uri("https://github.com/acme/payments-contracts/pull/42"), new CommitId("a1b2c3d")))),
        new ComparisonOutcome(
            new ComparisonBasis(new ComparedVersions(new ApiVersion(current), new ApiVersion(proposed)),
                new ComparisonPrint(new OperationsPrint("sha256:" + current), new OperationsPrint("sha256:" + proposed))),
            new ComparisonFindings(ComparisonState.ProposedAt(new DateTimeOffset(2027, 1, 10, 9, 20, 0, TimeSpan.Zero)), ChangedOperations.Of([]))));
}
