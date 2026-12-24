using Foundry.Application.TeamSpace.Published;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Port of <see cref="TeamSpaceServices"/> and <see cref="TeamSpaceNames"/> (FR-303, Q1, FR-607): the services each team space declares in its
/// <c>.foundry/services.yaml</c>, read from the folder of every team space.
/// </summary>
public interface ITeamServiceFilesGateway
{
    /// <summary>The services of every team space, as written; none for a team space without the file.</summary>
    ValueTask<IReadOnlyList<DeclaredService>> DeclaredAsync(CancellationToken cancellationToken);

    /// <summary>
    /// The name of every team space, whether it declares a service or not, and those of its services, as written; none when the team
    /// spaces cannot be listed or a file that is there does not read, which <see cref="DeclaredAsync"/> reads as no service.
    /// </summary>
    ValueTask<IReadOnlyList<string>?> NamesAsync(CancellationToken cancellationToken);
}
