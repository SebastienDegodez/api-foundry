using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.PartnerChanges;

/// <summary>A version of acme-payments a pull request proposes over the v2.3.0, its changes as diff.classifier v1 gives them.</summary>
internal static class PaymentsProposal
{
    internal static VersionComparison Of(PullRequestKey pullRequest, string version, DateTimeOffset at, IEnumerable<ChangedOperation> operations) => new(
        new ComparisonSubject(new ApiName("acme-payments"), new ProposingPullRequest(
            pullRequest, new PullRequestHead(new Uri($"https://github.com/{pullRequest.Repository.Value}/pull/42"), new CommitId("a1b2c3d")))),
        new ComparisonOutcome(
            new ComparisonBasis(new ComparedVersions(new ApiVersion("2.3.0"), new ApiVersion(version)),
                new ComparisonPrint(new OperationsPrint("sha256:2.3.0"), new OperationsPrint("sha256:" + version))),
            new ComparisonFindings(ComparisonState.ProposedAt(at), ChangedOperations.Of(operations))));

    /// <summary>A change at this place, its segments separated by dots: <c>body.reason</c>.</summary>
    internal static OperationChange Change(string part, string location, string kind, string value, string sign, string verdict) => new(
        new ChangeSite(new ChangePlace(new MessagePart(part), [.. location.Split('.', StringSplitOptions.RemoveEmptyEntries)]), new ChangeFacet(new ChangeKind(kind), new ChangeValue(value))),
        new ChangeJudgement(new ChangeSign(sign), new ChangeVerdict(verdict)));
}
