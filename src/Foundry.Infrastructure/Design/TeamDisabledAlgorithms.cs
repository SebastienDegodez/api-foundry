using Foundry.Application.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's port <see cref="IDisabledAlgorithms"/> answered by Team context's published query
/// <see cref="ITeamSpaceSettings"/> (E1.12): the read is delegated to it.
/// </summary>
public sealed class TeamDisabledAlgorithms(ITeamSpaceSettings settings) : IDisabledAlgorithms
{
    public DisabledAlgorithms Of(TeamSpaceId teamSpaceId) => settings.DisabledAlgorithmsOf(teamSpaceId);

    public ValueTask<DisabledAlgorithms> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        settings.DisabledAlgorithmsOfAsync(teamSpaceId, cancellationToken);
}
