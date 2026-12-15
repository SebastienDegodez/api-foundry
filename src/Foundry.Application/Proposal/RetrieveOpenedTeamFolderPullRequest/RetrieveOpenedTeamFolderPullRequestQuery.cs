using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Query: the pull request a person opened for a change of their team folder, read back from the forge (E5.3, E1.5).</summary>
public sealed record RetrieveOpenedTeamFolderPullRequestQuery(TeamSpaceId TeamSpaceId, TeamFolderChangeId Change);
