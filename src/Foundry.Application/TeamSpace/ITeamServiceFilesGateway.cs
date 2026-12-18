using Foundry.Application.TeamSpace.Published;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Port of <see cref="TeamSpaceServices"/> (FR-303, Q1): the services each team space declares in its
/// <c>.foundry/services.yaml</c>, read from the folder of every team space.
/// </summary>
public interface ITeamServiceFilesGateway
{
    /// <summary>The services of every team space, as written; none for a team space without the file.</summary>
    ValueTask<IReadOnlyList<DeclaredService>> DeclaredAsync(CancellationToken cancellationToken);
}
