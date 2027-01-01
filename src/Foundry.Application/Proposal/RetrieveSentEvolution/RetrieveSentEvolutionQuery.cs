using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Query: where the evolution an agent of this team space just proposed, or proposed before, stands (FR-204).</summary>
public sealed record RetrieveSentEvolutionQuery(TeamSpaceId TeamSpaceId, EvolutionId Id);
