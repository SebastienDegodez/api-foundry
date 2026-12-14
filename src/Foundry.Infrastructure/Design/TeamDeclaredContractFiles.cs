using Foundry.Application.Shared.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's port <see cref="IDeclaredContractFiles"/> answered by Team context's published <see cref="ITeamSpaceContracts"/>
/// (§11 Isolation): the repository and files a team space declared as its contracts, none before its setup.
/// </summary>
public sealed class TeamDeclaredContractFiles(ITeamSpaceContracts contracts) : IDeclaredContractFiles
{
    public DeclaredContractFiles? Of(TeamSpaceId teamSpaceId) => contracts.DeclaredFilesOf(teamSpaceId);

    public ValueTask<DeclaredContractFiles?> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        contracts.DeclaredFilesOfAsync(teamSpaceId, cancellationToken);
}
