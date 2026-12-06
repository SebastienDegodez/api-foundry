using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="TraceScenariosQuery"/>: reads the contract and links the scenarios to its operations; stores nothing.
/// </summary>
public sealed class TraceScenariosUseCase(IContractReaderGateway contractReader, ScenarioLinks scenarioLinks)
{
    public ScenarioCoverage Trace(TraceScenariosQuery query) =>
        scenarioLinks.Of(query.TeamSpaceId, contractReader.Read(query.Contract), query.Features);
}
