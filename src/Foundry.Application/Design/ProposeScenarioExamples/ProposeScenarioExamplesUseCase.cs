using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.Proposal;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="GenerateExamplesFromScenariosCommand"/> (E1.3) under the bounds of the feature files
/// (<see cref="ScenarioFileBounds"/>, checked first) and the API ownership rule: refused with
/// <c>ApiOwnedByAnotherTeam</c> when Microcks holds the API of the contract and another team owns it
/// (<see cref="IOwnedApis"/>, read through <see cref="IScenarioExampleSources"/>); generated otherwise.
/// </summary>
public sealed class ProposeScenarioExamplesUseCase(IScenarioExampleSources sources, IProposalSubmissions submissions)
{
    public void Handle(GenerateExamplesFromScenariosCommand command)
    {
        ScenarioFileBounds.Bounded(command.Features);
        sources.Owned().RequireChangeOf(command.TeamSpaceId, command.Contract);
        ScenarioExampleGenerations.Generate(command, sources, submissions);
    }
}
