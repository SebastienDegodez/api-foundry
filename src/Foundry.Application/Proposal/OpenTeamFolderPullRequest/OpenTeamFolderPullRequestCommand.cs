using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Command: a person opens the pull request of an edit of their team folder onto a base branch of a repository their team
/// space allows (E5.3, E1.5).
/// </summary>
public sealed record OpenTeamFolderPullRequestCommand(TeamSpaceId TeamSpaceId, TeamFolderEdit Edit, Reviewer Author, RepositoryBranch Base);
