using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>Port: the divergence decisions each team space's journal holds, as it reads them (E2.10, §11 Isolation).</summary>
public interface IKeptDivergenceDecisionsGateway
{
    /// <summary>The decisions the team space's journal holds, in the order they were kept; at most the <paramref name="limit"/> first.</summary>
    ValueTask<IReadOnlyList<DivergenceDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, int limit, CancellationToken cancellationToken);
}
