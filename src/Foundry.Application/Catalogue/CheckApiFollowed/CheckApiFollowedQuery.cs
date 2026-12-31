using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Query: whether the caller sees this API, or their team is still subscribed to it, asked before a subscription is withdrawn (FR-303).</summary>
public sealed record CheckApiFollowedQuery(ApiName Api, TeamSpaceId TeamSpace);
