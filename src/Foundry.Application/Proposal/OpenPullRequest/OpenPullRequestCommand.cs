using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Command: a person opens the pull request of a proposal onto a base branch of a repository (E1.5); the journal names
/// that person (E1.13).
/// </summary>
public sealed record OpenPullRequestCommand(ProposalId ProposalId, TeamSpaceId TeamSpaceId, RepositoryBranch Base, Reviewer OpenedBy);
