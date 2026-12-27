using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>What was decided, of which team space.</summary>
public sealed record SpaceArchiveChange(SpaceArchiveStep Step, TeamSpaceId Space);
