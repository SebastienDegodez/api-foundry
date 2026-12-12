using Foundry.Application.Catalogue;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The « Changements » page of an API as JSON (FR-301, NFR-03): its comparisons, the most recent first, each with the
/// version in force and the version proposed, its state (<c>proposed</c> or <c>merged</c>, with the date of the merge),
/// the pull request that proposes it, the date of the comparison, whether the classification was unavailable, and its
/// changes by operation with the verdict of <c>diff.classifier v1</c>, unchanged; whether it is the first version of its
/// name, with nothing to compare, and its import date.
/// </summary>
internal sealed record ApiChangesView(IReadOnlyList<VersionComparisonView> Comparisons, bool FirstVersion, DateTimeOffset? ImportedAt)
{
    public static ApiChangesView Of(ApiChangesViewModel changes) =>
        new([.. changes.Comparisons.Select(VersionComparisonView.Of)], changes.FirstVersion, changes.ImportedAt);
}

/// <summary>One comparison of the « Changements » page as JSON.</summary>
internal sealed record VersionComparisonView(
    string CurrentVersion,
    string ProposedVersion,
    string State,
    DateTimeOffset? MergedAt,
    PullRequestView PullRequest,
    DateTimeOffset ComparedAt,
    bool Unavailable,
    IReadOnlyList<OperationChangesView> Operations)
{
    public static VersionComparisonView Of(VersionComparisonViewModel comparison) =>
        new(comparison.CurrentVersion, comparison.ProposedVersion, comparison.State, comparison.MergedAt,
            new PullRequestView(comparison.PullRequest.Repository, comparison.PullRequest.Number, comparison.PullRequest.Address.ToString(), comparison.PullRequest.Head),
            comparison.ComparedAt, comparison.Unavailable,
            [.. comparison.Operations.Select(operation => new OperationChangesView(operation.Operation, operation.Key,
                [.. operation.Changes.Select(change => new ApiChangeView(change.Part, change.Location, change.Kind, change.Value, change.Sign, change.Verdict))]))]);
}

/// <summary>The pull request that proposes a version, as JSON.</summary>
internal sealed record PullRequestView(string Repository, int Number, string Url, string Head);

/// <summary>The changes of one operation, as JSON.</summary>
internal sealed record OperationChangesView(string Operation, string Key, IReadOnlyList<ApiChangeView> Changes);

/// <summary>One change as <c>diff.classifier v1</c> gives it, as JSON.</summary>
internal sealed record ApiChangeView(string Part, IReadOnlyList<string> Location, string Kind, string Value, string Sign, string Verdict);
