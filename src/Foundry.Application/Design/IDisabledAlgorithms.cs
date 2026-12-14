using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: the algorithms a team space switched off (E1.12, §11 Isolation), read by Test design's algorithm listing. Test design
/// reads no team folder itself: the composition root answers it through Team context's published <c>ITeamSpaceSettings</c>.
/// Holds only the read Test design makes.
/// </summary>
public interface IDisabledAlgorithms
{
    DisabledAlgorithms Of(TeamSpaceId teamSpaceId);

    ValueTask<DisabledAlgorithms> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
