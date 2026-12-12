namespace Foundry.Application.Shared.Design;

/// <summary>
/// What became of a pull request (FR-301): still open, merged on the date the forge gives, or closed without being
/// merged.
/// </summary>
public sealed record PullRequestOutcome(PullRequestState State, DateTimeOffset? MergedAt);

/// <summary>The state of a pull request, as its forge tells it.</summary>
public enum PullRequestState
{
    Open,
    Merged,
    Closed,
}
