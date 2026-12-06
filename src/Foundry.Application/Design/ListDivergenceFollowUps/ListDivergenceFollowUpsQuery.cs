using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>Query: what follows each divergence the team space sees now, by its settings and its decisions (E2.6, E2.10).</summary>
public sealed record ListDivergenceFollowUpsQuery(TeamSpaceId TeamSpaceId);
