using Foundry.Application.Shared.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="CheckScenarioFileQuery"/>: refuses a file longer than the bound (<see cref="ScenarioFileBounds"/>)
/// before reading it, links its scenarios to the operations of the contract as a generation would
/// (<see cref="ScenarioLinks"/>) and answers how many it holds and how many operations they link to; refuses a file that
/// holds no scenario the reader can read (<see cref="ScenarioFileWithoutScenarioException"/>). Stores nothing.
/// </summary>
public sealed class CheckScenarioFileUseCase(IContractReaderGateway contractReader, ScenarioLinks scenarioLinks)
{
    public ScenarioFileSummary Check(CheckScenarioFileQuery query)
    {
        var feature = ScenarioFileBounds.Bounded(query.Feature);
        var coverage = scenarioLinks.Of(query.TeamSpaceId, contractReader.Read(query.Contract), [feature]);
        var scenarios = coverage.Scenarios().Count;
        return scenarios == 0
            ? throw new ScenarioFileWithoutScenarioException(feature.Path)
            : new ScenarioFileSummary(feature.Path, scenarios, coverage.LinkedOperations().Count);
    }
}
