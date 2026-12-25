using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>The implementation of <see cref="IDeclaredTeamSpaces"/>: the team spaces the bindings of the instance name, then those of the folders. No entry point.</summary>
public sealed class DeclaredTeamSpaces(IInstanceBindings bindings, ITeamSpaceFoldersGateway folders) : IDeclaredTeamSpaces
{
    public async ValueTask<IReadOnlyList<TeamSpaceId>> DeclaredAsync(CancellationToken cancellationToken) =>
        [.. (await bindings.OwnersAsync(cancellationToken)).TeamSpaces.Union(await folders.TeamSpacesAsync(cancellationToken))];
}
