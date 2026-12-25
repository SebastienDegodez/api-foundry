namespace Foundry.Domain.Access;

/// <summary>
/// What an identity says of a person, which their rights are read from: the name the journals give them, and all they are for the roles,
/// their groups and their address when their provider verified it.
/// </summary>
public sealed record PersonStanding(string Login, IReadOnlyList<RoleHolder> Holders);
