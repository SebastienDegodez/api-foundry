using Foundry.Application.Design;
using Foundry.Application.Shared;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>Adapter of <see cref="IDivergenceDecisionSources"/>: forwards to the settings of the team space, decides nothing.</summary>
internal sealed class DivergenceDecisionSources(ITeamDivergenceSettingsGateway settings, IUserAuthorization user) : IDivergenceDecisionSources
{
    public IUserAuthorization User() => user;

    public ValueTask<DivergenceHandling> HandlingOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        settings.HandlingOfAsync(teamSpaceId, cancellationToken);
}
