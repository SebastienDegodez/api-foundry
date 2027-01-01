using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Port: the APIs a team space owns now, which it decides the evolutions of.</summary>
public interface IApisOfTeamSpace
{
    Task<IReadOnlyList<ApiName>> OwnedByAsync(TeamSpaceId space, CancellationToken cancellationToken);
}
