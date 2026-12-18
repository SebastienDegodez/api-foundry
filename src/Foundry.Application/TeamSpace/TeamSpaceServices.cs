using Foundry.Application.TeamSpace.Published;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// The implementation of <see cref="ITeamSpaceServices"/> (FR-303, Q1): the services every team space declares, read again
/// on every call from their folders, a blank name left out and each name of a team space once. No entry point: the catalogue
/// calls it through the interface.
/// </summary>
public sealed class TeamSpaceServices(ITeamServiceFilesGateway files) : ITeamSpaceServices
{
    public async ValueTask<IReadOnlyList<DeclaredService>> DeclaredAsync(CancellationToken cancellationToken) =>
        [.. (await files.DeclaredAsync(cancellationToken))
            .Select(declared => declared with { Service = declared.Service.Trim() })
            .Where(declared => declared.Service.Length > 0)
            .Distinct()];
}
