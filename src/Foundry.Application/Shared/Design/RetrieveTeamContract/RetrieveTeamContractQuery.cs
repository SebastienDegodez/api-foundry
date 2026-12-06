using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// Query: one contract of a team space as its source holds it now (E1.9, E1.15): its source (<c>microcks</c> or
/// <c>git</c>), its artifact and the API it names.
/// </summary>
public sealed record RetrieveTeamContractQuery(TeamSpaceId TeamSpaceId, string Source, string Artifact, ApiIdentity Api);
