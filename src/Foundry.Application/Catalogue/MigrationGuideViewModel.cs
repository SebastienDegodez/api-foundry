namespace Foundry.Application.Catalogue;

/// <summary>
/// One migration guide of a breaking change (FR-304, FR-410, NFR-02), as the review of the owner team and the published
/// guides show it: its identifier, the versions compared, the operation (its <c>operationId</c> or <c>VERB /path</c>) and
/// its <c>VERB /path</c>, the change as <c>diff.classifier v1</c> gave it, the calls before and after in C# with the verified
/// example they are drawn from (none when no verified example illustrates the change), its state (<c>proposed</c>,
/// <c>accepted</c>, <c>rejected</c>), and once accepted the explanation accepted, the team that reviewed it and when.
/// </summary>
public sealed record MigrationGuideViewModel(
    string Id,
    string CurrentVersion,
    string ProposedVersion,
    string Operation,
    string Key,
    ApiChangeViewModel Change,
    MigrationCallsViewModel? Calls,
    string State,
    string? Explanation,
    string? ReviewedBy,
    DateTimeOffset? ReviewedAt)
{
    /// <summary>The state of a guide no one reviewed yet.</summary>
    public const string Proposed = "proposed";

    /// <summary>The state of a guide the owner team accepted: it is published.</summary>
    public const string Accepted = "accepted";

    /// <summary>The state of a guide the owner team rejected: nothing is published.</summary>
    public const string Rejected = "rejected";
}

/// <summary>The call before and after in C# of a guide, and the verified example they are drawn from; no call after for an operation removed.</summary>
public sealed record MigrationCallsViewModel(string Example, string Before, string? After);
