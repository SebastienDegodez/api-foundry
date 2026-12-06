using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Command: Foundry opened this pull request for a proposal of a team space; the team's rule of automatic merge takes it
/// when the proposal qualifies (E4.3).
/// </summary>
public sealed record ScheduleAutomaticMergeCommand(ProposalId ProposalId, TeamSpaceId TeamSpaceId, PullRequestLocation PullRequest);
