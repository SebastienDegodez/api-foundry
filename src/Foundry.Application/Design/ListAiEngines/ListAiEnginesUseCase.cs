using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Lists the AI engines the instance enables for the team space, and the one it chose among them (E4.5, §11 Isolation).
/// A provider enabled for other team spaces only is never listed, and a choice of a provider not enabled for it is no
/// choice. The Java <c>ListAiEngines</c> query only carried the team space.
/// </summary>
public sealed class ListAiEnginesUseCase(IAiEngineGateway engine, RetrieveAiChoiceUseCase retrieveChoice)
{
    public AiEnginesViewModel List(TeamSpaceId teamSpaceId)
    {
        var engines = engine.Enabled().Where(enabled => enabled.Spaces.Admits(teamSpaceId)).ToList();
        var chosen = retrieveChoice.Retrieve(teamSpaceId).Provider;
        return new AiEnginesViewModel([.. engines], chosen is not null && engines.Any(enabled => enabled.Provider.Equals(chosen)) ? chosen : null);
    }
}
