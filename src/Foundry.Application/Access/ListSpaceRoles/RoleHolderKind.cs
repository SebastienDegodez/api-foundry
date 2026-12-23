using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Whom a role is given to, as the Administration shows it.</summary>
public enum RoleHolderKind
{
    Group,
    Person,
}

internal static class RoleHolderKinds
{
    internal static RoleHolderKind Of(RoleHolder holder) => holder is PersonEmail ? RoleHolderKind.Person : RoleHolderKind.Group;
}
