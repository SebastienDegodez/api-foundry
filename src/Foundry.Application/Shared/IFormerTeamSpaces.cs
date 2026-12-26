using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared;

/// <summary>Port: the archived team spaces the caller had a role in (A2.2). It opens nothing there: it only lets them read what became of what they asked.</summary>
public interface IFormerTeamSpaces
{
    /// <summary>These spaces, by identifier; none once they are restored.</summary>
    Task<IReadOnlyList<TeamSpaceId>> ReadAsync(CancellationToken cancellationToken);
}
