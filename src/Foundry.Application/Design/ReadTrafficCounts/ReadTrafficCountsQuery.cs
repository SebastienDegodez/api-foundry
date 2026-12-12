using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>Query: the traffic counts of the APIs a team space owns or shares, as its team space shows them (FR-102, FR-103).</summary>
public sealed record ReadTrafficCountsQuery(TeamSpaceId TeamSpaceId);
