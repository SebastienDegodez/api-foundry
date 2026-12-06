using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Query of the open host service: the links this team space declares between the operations of its contracts, in
/// <c>.foundry/dictionaries/links.yaml</c> (E3.4).
/// </summary>
public sealed record RetrieveTeamLinksQuery(TeamSpaceId TeamSpaceId);
