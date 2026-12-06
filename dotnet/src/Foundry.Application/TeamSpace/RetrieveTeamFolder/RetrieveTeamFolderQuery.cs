using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Query: what a member of a team space can edit in its folder (E5.3), and where a change can be opened (§11 Isolation).
/// </summary>
public sealed record RetrieveTeamFolderQuery(TeamSpaceId TeamSpaceId);
