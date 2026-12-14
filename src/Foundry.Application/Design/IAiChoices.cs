using Foundry.Application.TeamSpace.Published;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: the AI engine a team space chose (E4.5), read by Test design's example generation and AI engine listing. Test design
/// reads no team settings itself: the composition root answers it through Team context's published <c>ITeamSpaceSettings</c>.
/// Holds only the read Test design makes.
/// </summary>
public interface IAiChoices
{
    AiChoice Of(TeamSpaceId teamSpaceId);

    ValueTask<AiChoice> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
