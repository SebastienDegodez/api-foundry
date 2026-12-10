using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Query: one proposed contract of the team space, whole, to read it again (FR-107).</summary>
public sealed record RetrieveProposedContractQuery(TeamSpaceId TeamSpaceId, string Id);
