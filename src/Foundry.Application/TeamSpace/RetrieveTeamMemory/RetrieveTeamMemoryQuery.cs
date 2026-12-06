using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Query: the memory of the caller's team space (E4.2): the values proposed for promotion and the files already promoted.
/// </summary>
public sealed record RetrieveTeamMemoryQuery(TeamSpaceId TeamSpaceId);
