using Foundry.Application.TeamSpace.Published;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// The implementation of <see cref="ITeamSpaceNames"/> (FR-607): the names of the folders of the team spaces with the services
/// they declare and the repositories their settings allow, then the repositories the instance binds and those an administrator
/// ever attached, detached since or not, with their spaces, and the spaces an API was ever assigned to, all read again on every call. No entry point: the catalogue calls it
/// through the interface.
/// </summary>
public sealed class TeamSpaceNames(ITeamNameFilesGateway files, IKeptRepositoriesGateway repositories, IKeptAssignmentsGateway assignments) : ITeamSpaceNames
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
            var assigned = await assignments.ReadAsync(cancellationToken);
            return new KnownTeamNames([.. written.Names, .. held.SpacesEverHolding().Union(assigned.SpacesEverAssigned()).Select(space => space.Value)], [.. written.Repositories, .. held.RepositoriesEverHeld()]);
        }
        catch (Exception unreadable) when (unreadable is TeamRepositoriesUnreadableException or ApiAssignmentsUnreadableException)
        {
            return null;
        }
    }
}
