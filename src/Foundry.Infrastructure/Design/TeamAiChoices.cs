using Foundry.Application.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's port <see cref="IAiChoices"/> answered by Team context's published query
/// <see cref="ITeamSpaceSettings"/> (E4.5): the read is delegated to it.
/// </summary>
public sealed class TeamAiChoices(ITeamSpaceSettings settings) : IAiChoices
{
    public AiChoice Of(TeamSpaceId teamSpaceId) => settings.AiChoiceOf(teamSpaceId);

    public ValueTask<AiChoice> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        settings.AiChoiceOfAsync(teamSpaceId, cancellationToken);
}
