using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>
/// The team spaces a person may ask to join (A2.10): every one the register knows, but the identifiers no space may have. Only their names
/// are told, nothing of what they hold.
/// </summary>
public sealed class JoinableSpaces(SpaceRegister register, IReadOnlyCollection<TeamSpaceId> reserved)
{
    /// <summary>These spaces, by identifier.</summary>
    public IReadOnlyList<TeamSpaceId> Spaces => [.. register.Spaces.Where(space => !reserved.Contains(space))];

    /// <summary>The name this space is shown under; none before one was given.</summary>
    public SpaceName? NameOf(TeamSpaceId space) => register.NameOf(space);

    /// <summary>Refuses, with <see cref="SpaceUnknownException"/>, a space that is none of them, or no longer.</summary>
    public void Require(TeamSpaceId space)
    {
        if (!Spaces.Contains(space))
        {
            throw new SpaceUnknownException(space);
        }
    }
}
