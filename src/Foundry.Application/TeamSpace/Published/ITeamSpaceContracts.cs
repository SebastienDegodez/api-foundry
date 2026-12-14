using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Published query interface of Team context's contract setup (§11 Isolation): the repository and the files a team space
/// declared as its contracts, as plain records. Synchronous while the downstream ports it serves are. Implemented by
/// TeamSpaceContracts of Team context.
/// </summary>
public interface ITeamSpaceContracts
{
    /// <summary>The repository and files the team space declared for its contracts; none before its setup.</summary>
    DeclaredContractFiles? DeclaredFilesOf(TeamSpaceId teamSpaceId);

    /// <summary>Async twin of <see cref="DeclaredFilesOf"/>.</summary>
    ValueTask<DeclaredContractFiles?> DeclaredFilesOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
