using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>Port: the APIs a team space owns, read in the catalogue.</summary>
public interface ITeamApis
{
    /// <summary>The names of those a person of these teams sees; none before the first pass of the catalogue.</summary>
    Task<IReadOnlyList<ApiName>> OwnedByAsync(TeamSpaceId teamSpace, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken);
}
