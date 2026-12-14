using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="CheckScenarioFileQuery"/>: refuses a file longer than the bound (<see cref="ScenarioFileBounds"/>)
/// before reading it, links its scenarios to the operations of the contract as a generation would
/// (<see cref="IScenarioLinkSources"/>) and answers how many it holds and how many operations they link to; refuses a file that
/// holds no scenario the reader can read (<see cref="ScenarioFileWithoutScenarioException"/>). Stores nothing.
/// </summary>
public sealed class CheckScenarioFileUseCase(IContractReaderGateway contractReader, IScenarioLinkSources scenarioSources)
{
    public ScenarioFileSummary Check(CheckScenarioFileQuery query)
    {
        var feature = ScenarioFileBounds.Bounded(query.Feature);
        var contract = contractReader.Read(query.Contract);
        var mappings = scenarioSources.Mappings(query.TeamSpaceId);
        var coverage = ScenarioLinker.Link([.. new[] { feature }.SelectMany(scenarioSources.Read)], mappings, contract.OperationKeys());
        var scenarios = coverage.Scenarios().Count;
        return scenarios == 0
            ? throw new ScenarioFileWithoutScenarioException(feature.Path)
            : new ScenarioFileSummary(feature.Path, scenarios, coverage.LinkedOperations().Count);
    }
}
