using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// Port: the contract files a team space declares in its team folder, the repository and files of its contracts; none
/// before its setup (§11 Isolation). Test design reads no team folder itself: the composition root answers it through
/// Team context's published <c>ITeamSpaceContracts</c>.
/// </summary>
public interface IDeclaredContractFiles
{
    DeclaredContractFiles? Of(TeamSpaceId teamSpaceId);

    /// <summary>Async twin of <see cref="Of"/>.</summary>
    ValueTask<DeclaredContractFiles?> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
