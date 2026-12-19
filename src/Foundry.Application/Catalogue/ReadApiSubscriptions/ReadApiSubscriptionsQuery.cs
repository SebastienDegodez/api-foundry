using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Query: the teams subscribed to an API beside each operation its comparisons change, and those of the caller's team (FR-303).</summary>
public sealed record ReadApiSubscriptionsQuery(ApiName Api, TeamSpaceId TeamSpace);
