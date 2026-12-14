using Foundry.Application.TeamSpace.Published;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: what a generation of a team space needs from its configuration (E1.7, E1.16, PRD §9), read by Test design's example
/// generation and traffic proposals. Test design reads no team folder itself: the composition root answers it through Team
/// context's published <c>ITeamSpaceSettings</c>. Holds only the reads Test design makes.
/// </summary>
public interface IGenerationSettings
{
    GenerationSettings Of(TeamSpaceId teamSpaceId);

    ValueTask<GenerationSettings> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    ValueTask<GenerationSettings?> IfSeededAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
