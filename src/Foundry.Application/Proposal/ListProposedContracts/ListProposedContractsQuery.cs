using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Query: the contracts Foundry proposed from the traffic of the team space's flows without a contract (FR-107).</summary>
public sealed record ListProposedContractsQuery(TeamSpaceId TeamSpaceId);
