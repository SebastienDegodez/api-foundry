using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Query: the settings of a team space the Settings screen shows (PRD §19, §10): its pull request language and the retention
/// of its traffic.
/// </summary>
public sealed record RetrieveSpaceSettingsQuery(TeamSpaceId TeamSpaceId);
