using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Which AI provider the team space chose (E4.5), from the team space's own folder, read again on every call: the
/// provider its <c>config.yaml</c> names, none when it allows no AI. The Java <c>RetrieveAiChoice</c> query only carried
/// the team space.
/// </summary>
public sealed class RetrieveAiChoiceUseCase(ITeamAiChoicesGateway choices)
{
    public AiChoice Retrieve(TeamSpaceId teamSpaceId) => new(choices.AiProviderOf(teamSpaceId));
}
