using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>Query: the follow-up of one divergence the team space sees now, by its settings and its decisions (E2.6, E2.10).</summary>
public sealed record ReadDivergenceFollowUpQuery(TeamSpaceId TeamSpaceId, DivergenceId Divergence);
