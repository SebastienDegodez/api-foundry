using Foundry.Application.Shared;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>What a decision on a divergence is checked on: the rights of the user who takes it, and how their team space handles its divergences (E2.6).</summary>
public interface IDivergenceDecisionSources
{
    IUserAuthorization User();

    ValueTask<DivergenceHandling> HandlingOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
