using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.SharedKernel.Events;

namespace Foundry.Application.Proposal;

/// <summary>
/// Domain event of Proposal (AGENTS.md section 6): the forge opened and pinned the pull request of a proposal of a team
/// space, by its number and the commit Foundry pushed (E4.3). The team's rule of automatic merge reacts to it
/// (<see cref="MergeAutomaticallyUseCase"/>); a failure of that reaction never undoes the opening.
/// </summary>
public sealed record ProposalPullRequestOpened(ProposalId ProposalId, TeamSpaceId TeamSpaceId, PullRequestLocation PullRequest) : IDomainEvent;
