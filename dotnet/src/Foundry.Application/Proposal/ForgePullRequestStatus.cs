namespace Foundry.Application.Proposal;

/// <summary>
/// Read model: what a forge reports of a pull request (E4.3): its number on the forge, the commit at its head, whether it
/// would merge it now, and its own words: the merge commit once merged, otherwise why not.
/// </summary>
public sealed record ForgePullRequestStatus(string Number, string Head, MergeReadiness Readiness, string Words);
