using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>
/// What a personal token is limited to (A6.1): one team space and a permission. It gives nothing by itself: it only takes away from
/// the rights the person has at the time of the call.
/// </summary>
public sealed record TokenScope(TeamSpaceId Space, TokenAbility Permission)
{
    /// <summary>The strongest role a token leaves its person: it manages the team space with the administration alone.</summary>
    internal SpaceRole StrongestRole => Permission switch
    {
        TokenAbility.Administration => SpaceRole.Administrator,
        TokenAbility.Reading => SpaceRole.Reader,
        _ => SpaceRole.Contributor,
    };

    /// <summary>Whether the token has this permission, by itself or by a stronger one.</summary>
    public bool Holds(TokenAbility needed) => Permission >= needed;

    /// <summary>This scope once no token has more than this permission: a weaker one stays as it is.</summary>
    internal TokenScope AtMost(TokenAbility strongest) => Holds(strongest) ? this with { Permission = strongest } : this;
}
