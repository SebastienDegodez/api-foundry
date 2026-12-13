using Foundry.Application.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's port <see cref="IAiChoices"/> answered by Team context's open host service
/// <see cref="RetrieveAiChoiceUseCase"/> (E4.5): the read is delegated to it.
/// </summary>
public sealed class TeamAiChoices(RetrieveAiChoiceUseCase choices) : IAiChoices
{
    public AiChoice Of(TeamSpaceId teamSpaceId) => choices.Retrieve(teamSpaceId);
}
