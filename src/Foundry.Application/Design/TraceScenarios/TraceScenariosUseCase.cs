using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="TraceScenariosQuery"/>: reads the contract and links the scenarios to its operations; stores nothing.
/// </summary>
public sealed class TraceScenariosUseCase(IContractReaderGateway contractReader, IScenarioLinkSources scenarioSources)
{
    public ScenarioCoverage Trace(TraceScenariosQuery query)
    {
        var contract = contractReader.Read(query.Contract);
        var mappings = scenarioSources.Mappings(query.TeamSpaceId);
        return ScenarioLinker.Link([.. query.Features.SelectMany(scenarioSources.Read)], mappings, contract.OperationKeys());
    }
}
