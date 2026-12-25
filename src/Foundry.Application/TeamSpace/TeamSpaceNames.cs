using Foundry.Application.TeamSpace.Published;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// The implementation of <see cref="ITeamSpaceNames"/> (FR-607): the names of the folders of the team spaces with the services
/// they declare and the repositories their settings allow, then the repositories the instance binds and those an administrator
/// ever attached, detached since or not, with their spaces, all read again on every call. No entry point: the catalogue calls it
/// through the interface.
/// </summary>
public sealed class TeamSpaceNames(ITeamNameFilesGateway files, IKeptRepositoriesGateway repositories) : ITeamSpaceNames
{
    public async ValueTask<KnownTeamNames?> KnownAsync(CancellationToken cancellationToken)
    {
        if (await files.ReadAsync(cancellationToken) is not { } written)
        {
            return null;
        }

        try
        {
            var held = await repositories.ReadAsync(cancellationToken);
            return new KnownTeamNames([.. written.Names, .. held.SpacesEverHolding().Select(space => space.Value)], [.. written.Repositories, .. held.RepositoriesEverHeld()]);
        }
        catch (TeamRepositoriesUnreadableException)
        {
            return null;
        }
    }
}
