using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Query: the examples a team space's pull requests delivered or propose to deliver (FR-104).</summary>
public sealed record ListDeliveredExamplesQuery(TeamSpaceId TeamSpaceId);
