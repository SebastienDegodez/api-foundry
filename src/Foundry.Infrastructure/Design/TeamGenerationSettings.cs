using Foundry.Application.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's port <see cref="IGenerationSettings"/> answered by Team context's published query
/// <see cref="ITeamSpaceSettings"/> (E1.7, E1.16): the reads are delegated to it.
/// </summary>
public sealed class TeamGenerationSettings(ITeamSpaceSettings settings) : IGenerationSettings
{
    public GenerationSettings Of(TeamSpaceId teamSpaceId) => settings.Generation(teamSpaceId);

    public GenerationSettings? IfSeeded(TeamSpaceId teamSpaceId) => settings.GenerationIfSeeded(teamSpaceId);

    public ValueTask<GenerationSettings> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        settings.GenerationAsync(teamSpaceId, cancellationToken);

    public ValueTask<GenerationSettings?> IfSeededAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        settings.GenerationIfSeededAsync(teamSpaceId, cancellationToken);
}
