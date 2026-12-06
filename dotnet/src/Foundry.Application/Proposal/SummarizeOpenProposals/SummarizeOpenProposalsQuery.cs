using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Query: what waits for a decision in a team space, over every proposal not yet approved (E1.5; PRD §19, Vue d'ensemble, zones 1 and 5).</summary>
public sealed record SummarizeOpenProposalsQuery(TeamSpaceId TeamSpaceId);
