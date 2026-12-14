using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Lists the AI engines the instance enables for the team space, and the one it chose among them (E4.5, §11 Isolation).
/// A provider enabled for other team spaces only is never listed, and a choice of a provider not enabled for it is no
/// choice.
/// </summary>
public sealed class ListAiEnginesUseCase(IAiEngineGateway engine, IAiChoices choices)
{
    public async Task<AiEnginesViewModel> ListAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        var engines = engine.Enabled().Where(enabled => enabled.Spaces.Admits(teamSpaceId)).ToList();
        var chosen = (await choices.OfAsync(teamSpaceId, cancellationToken)).Provider;
        return new AiEnginesViewModel([.. engines], chosen is not null && engines.Any(enabled => enabled.Provider.Equals(chosen)) ? chosen : null);
    }
}
