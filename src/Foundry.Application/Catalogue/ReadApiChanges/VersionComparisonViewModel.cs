namespace Foundry.Application.Catalogue;

/// <summary>
/// One comparison of the « Changements » page (FR-301, NFR-03): the version in force and the version a pull request
/// proposes (« v2.4.1 → v3.0.0 »), its state (<c>proposed</c>, or <c>merged</c> with the date the forge gives), the pull
/// request that proposes it, when it was compared, whether the classification was unavailable, and its changes grouped by
/// operation.
/// </summary>
public sealed record VersionComparisonViewModel(
    string CurrentVersion,
    string ProposedVersion,
    string State,
    DateTimeOffset? MergedAt,
    ProposingPullRequestViewModel PullRequest,
    DateTimeOffset ComparedAt,
    bool Unavailable,
    IReadOnlyList<OperationChangesViewModel> Operations)
{
    /// <summary>The state of a comparison whose pull request is still open.</summary>
    public const string Proposed = "proposed";

    /// <summary>The state of a comparison whose pull request was merged, kept until the next version.</summary>
    public const string Merged = "merged";
}

/// <summary>The pull request that proposes a version: its repository, its number, its address and its head commit.</summary>
public sealed record ProposingPullRequestViewModel(string Repository, int Number, Uri Address, string Head);

/// <summary>
/// The changes of one operation, named by its identifier (<c>refunds.create</c>) when the contract gives one, and by its
/// verb and path (<c>POST /refunds</c>) as <c>diff.classifier v1</c> names it.
/// </summary>
public sealed record OperationChangesViewModel(string Operation, string Key, IReadOnlyList<ApiChangeViewModel> Changes);

/// <summary>
/// One change, as <c>diff.classifier v1</c> gives it, unchanged: its part (<c>request</c> or the response status), its
/// location, its kind, its value, its sign (<c>removed</c>, <c>added</c>) and its verdict (<c>breaking</c>,
/// <c>compatible</c>, <c>risky</c>).
/// </summary>
public sealed record ApiChangeViewModel(string Part, IReadOnlyList<string> Location, string Kind, string Value, string Sign, string Verdict);
