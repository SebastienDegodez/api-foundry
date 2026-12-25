using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>The implementation of <see cref="IDeclaredTeamSpaces"/>: the team spaces the bindings of the instance name, those of the folders, then those an API is assigned to. No entry point.</summary>
public sealed class DeclaredTeamSpaces(IInstanceBindings bindings, ITeamSpaceFoldersGateway folders, ITeamSpaceAssignments assignments) : IDeclaredTeamSpaces
{
    public async ValueTask<IReadOnlyList<TeamSpaceId>> DeclaredAsync(CancellationToken cancellationToken) =>
        [.. (await bindings.OwnersAsync(cancellationToken)).TeamSpaces.Union(await folders.TeamSpacesAsync(cancellationToken)).Union((await assignments.AssignedAsync(cancellationToken)).Spaces())];
}
