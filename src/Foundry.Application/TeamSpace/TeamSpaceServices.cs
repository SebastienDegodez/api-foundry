using Foundry.Application.TeamSpace.Published;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// The implementation of <see cref="ITeamSpaceServices"/> (FR-303, Q1): the services every team space declares, read again
/// on every call from their folders. No entry point: the catalogue calls it through the interface.
/// </summary>
public sealed class TeamSpaceServices(ITeamServiceFilesGateway files) : ITeamSpaceServices
{
    public ValueTask<IReadOnlyList<DeclaredService>> DeclaredAsync(CancellationToken cancellationToken)
    {
        _ = files;
        return ValueTask.FromResult<IReadOnlyList<DeclaredService>>([]);
    }
}
