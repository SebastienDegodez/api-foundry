using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Query of the open host service: the transitions this team space declares between the states of its resources, in
/// <c>.foundry/dictionaries/transitions.yaml</c> (E3.5, §14).
/// </summary>
public sealed record RetrieveTeamTransitionsQuery(TeamSpaceId TeamSpaceId);
