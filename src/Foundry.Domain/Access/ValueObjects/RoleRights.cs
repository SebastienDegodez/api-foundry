namespace Foundry.Domain.Access;

/// <summary>What a role in a team space gives on every API of this space.</summary>
internal static class RoleRights
{
    internal static ApiRight OnEveryApi(this SpaceRole role) => role switch
    {
        SpaceRole.Administrator => ApiRight.Manage,
        SpaceRole.Contributor => ApiRight.Modify,
        _ => ApiRight.Read,
    };
}
