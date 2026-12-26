using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>Who wants to join which team space (A2.10): the person by their verified address, as the roles given by name.</summary>
public sealed record JoinWish(TeamSpaceId Space, PersonEmail Person);
