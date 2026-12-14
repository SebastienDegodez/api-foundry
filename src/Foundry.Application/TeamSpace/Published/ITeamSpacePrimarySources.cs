using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Published query interface of Team context's contract sources (E1.19): the source a team space holds as primary for its
/// contracts, Microcks or its repository. Synchronous while the downstream port it serves is. Implemented by
/// TeamSpacePrimarySources of Team context.
/// </summary>
public interface ITeamSpacePrimarySources
{
    /// <summary>The source the team space holds as primary for its contracts.</summary>
    PrimarySource PrimarySourceOf(TeamSpaceId teamSpaceId);

    /// <summary>Async twin of <see cref="PrimarySourceOf"/>.</summary>
    ValueTask<PrimarySource> PrimarySourceOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
