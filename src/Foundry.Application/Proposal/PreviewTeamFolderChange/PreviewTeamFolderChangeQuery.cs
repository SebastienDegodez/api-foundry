using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Query: the pull request an edit of the team folder would open (E5.3); nothing is written.</summary>
public sealed record PreviewTeamFolderChangeQuery(TeamSpaceId TeamSpaceId, TeamFolderEdit Edit, Reviewer Author);
