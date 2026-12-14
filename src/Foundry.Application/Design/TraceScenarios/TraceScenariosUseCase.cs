using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="TraceScenariosQuery"/>: reads the contract and links the scenarios to its operations; stores nothing.
/// </summary>
public sealed class TraceScenariosUseCase(IContractReaderGateway contractReader, IScenarioLinkSources scenarioSources)
{
    public async ValueTask<ScenarioCoverage> TraceAsync(TraceScenariosQuery query, CancellationToken cancellationToken)
    {
        var contract = await contractReader.ReadAsync(query.Contract, cancellationToken);
        var mappings = await scenarioSources.MappingsAsync(query.TeamSpaceId, cancellationToken);
        List<Scenario> scenarios = [];
        foreach (var feature in query.Features)
        {
            scenarios.AddRange(await scenarioSources.ReadAsync(feature, cancellationToken));
        }

        return ScenarioLinker.Link(scenarios, mappings, contract.OperationKeys());
    }
}
