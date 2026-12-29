using Foundry.Application.Shared;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="CheckScenarioFileQuery"/>: refuses a file longer than the bound (<see cref="ScenarioFileBounds"/>)
/// before reading it, links its scenarios to the operations of the contract as a generation would
/// (<see cref="IScenarioLinkSources"/>) and answers how many it holds and how many operations they link to; refuses a file that
/// holds no scenario the reader can read (<see cref="ScenarioFileWithoutScenarioException"/>). Stores nothing.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class CheckScenarioFileUseCase(IContractReaderGateway contractReader, IScenarioLinkSources scenarioSources, IUserAuthorization user)
{
    public async ValueTask<ScenarioFileSummary> CheckAsync(CheckScenarioFileQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        var feature = ScenarioFileBounds.Bounded(query.Feature);
        var contract = await contractReader.ReadAsync(query.Contract, cancellationToken);
        var mappings = await scenarioSources.MappingsAsync(query.TeamSpaceId, cancellationToken);
        var coverage = ScenarioLinker.Link([.. await scenarioSources.ReadAsync(feature, cancellationToken)], mappings, contract.OperationKeys());
        var scenarios = coverage.Scenarios().Count;
        return scenarios == 0
            ? throw new ScenarioFileWithoutScenarioException(feature.Path)
            : new ScenarioFileSummary(feature.Path, scenarios, coverage.LinkedOperations().Count);
    }
}
