using Foundry.Application.TeamSpace.Published;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// The implementation of <see cref="ITeamSpaceNames"/> (FR-607): the names of the folders of the team spaces with the services
/// they declare and the repositories their settings allow, read again on every call, and the bindings of the instance. No entry point: the catalogue calls it through the
/// interface.
/// </summary>
public sealed class TeamSpaceNames(ITeamNameFilesGateway files, IInstanceBindings bindings) : ITeamSpaceNames
{
    public async ValueTask<KnownTeamNames?> KnownAsync(CancellationToken cancellationToken)
    {
        var owners = bindings.Owners();
        return await files.ReadAsync(cancellationToken) is { } written
            ? new KnownTeamNames([.. written.Names, .. owners.TeamSpaces.Select(team => team.Value)], [.. written.Repositories, .. owners.Repositories])
            : null;
    }
}
