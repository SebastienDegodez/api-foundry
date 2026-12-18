using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Query: the notices to the consumers kept for a team space, as its Overview shows them (FR-303, Q3).</summary>
public sealed record ReadConsumerNoticesQuery(TeamSpaceId TeamSpace);
