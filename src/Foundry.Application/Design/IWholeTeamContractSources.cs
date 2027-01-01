using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: the contracts of a team space, those private to other teams included, for the audit and the evolution of a contract: they keep
/// those the team space owns alone, by the assignments as an administrator made them.
/// </summary>
public interface IWholeTeamContractSources : ITeamContractSources
{
    /// <summary>The contract of the team's declared repository at that path, on the main branch; none when it is not read or does not answer.</summary>
    ValueTask<RepositoryContract?> AtAsync(TeamSpaceId teamSpaceId, string path, CancellationToken cancellationToken);
}
