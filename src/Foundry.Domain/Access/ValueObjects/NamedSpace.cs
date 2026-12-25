using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>A team space, by its identifier, and the name it is shown under (A2.2).</summary>
public sealed record NamedSpace(TeamSpaceId Space, SpaceName Name)
{
    /// <summary>The longest identifier of a space created: it names a folder, a group and a segment of an address.</summary>
    private const int LongestIdentifier = 63;

    /// <summary>
    /// What an administrator typed; refused with <see cref="SpaceIdentifierUnreadableException"/> when the identifier names no
    /// team space, then with <see cref="SpaceNameUnreadableException"/>.
    /// </summary>
    public static NamedSpace Typed(string? identifier, string? name)
    {
        var space = TeamSpaceId.IsTeamSpace(identifier) ? new TeamSpaceId(identifier!) : throw new SpaceIdentifierUnreadableException();
        return new NamedSpace(space, SpaceName.Named(name) ?? throw new SpaceNameUnreadableException());
    }

    /// <summary>
    /// The space to create; refused with <see cref="SpaceIdentifierUnreadableException"/> when its identifier is too long, and
    /// with <see cref="SpaceIdentifierReservedException"/> when it is one of <paramref name="reserved"/>.
    /// </summary>
    public NamedSpace Creatable(IReadOnlyCollection<TeamSpaceId> reserved)
    {
        if (Space.Value.Length > LongestIdentifier)
        {
            throw new SpaceIdentifierUnreadableException();
        }

        return reserved.Contains(Space) ? throw new SpaceIdentifierReservedException(Space) : this;
    }
}
