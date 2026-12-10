namespace Foundry.Domain.Proposal;

/// <summary>How and when a pull request settled: <see cref="PullRequestState.Merged"/> or <see cref="PullRequestState.Closed"/>.</summary>
public sealed record PullRequestSettlement(PullRequestState State, DateTimeOffset SettledAt);
