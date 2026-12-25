using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// The team space, the forge and the repository as an administrator typed them, read once their right is checked: anyone else is
/// refused the same way whatever they typed.
/// </summary>
public sealed record TypedRepository(string? Space, string? Forge, string? Repository)
{
    /// <summary>
    /// What was typed, the repository named as the settings of the instance name one, without the spaces around it; refused with
    /// <see cref="AttachedSpaceUnknownException"/> for what identifies no space, then with <see cref="RepositoryNameUnreadableException"/>.
    /// </summary>
    internal SpaceRepository Read()
    {
        var space = TeamSpaceId.IsTeamSpace(Space) ? new TeamSpaceId(Space!) : throw new AttachedSpaceUnknownException(Space ?? string.Empty);
        try
        {
            return new SpaceRepository(space, new RepositoryName(Domain.SharedKernel.Forge.Named(Forge), Repository?.Trim() ?? string.Empty));
        }
        catch (RepositoryLocationInvalidException)
        {
            throw new RepositoryNameUnreadableException();
        }
    }
}
