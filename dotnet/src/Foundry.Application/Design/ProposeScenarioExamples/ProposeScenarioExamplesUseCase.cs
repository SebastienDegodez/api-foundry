using Foundry.Application.Shared.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="GenerateExamplesFromScenariosCommand"/> (E1.3) under the bounds of the feature files
/// (<see cref="ScenarioFileBounds"/>, checked first) and the API ownership rule: refused with
/// <c>ApiOwnedByAnotherTeam</c> when Microcks holds the API of the contract and another team owns it
/// (<see cref="ApiChangeRights"/>); generated otherwise.
/// </summary>
public sealed class ProposeScenarioExamplesUseCase(ApiChangeRights rights, GenerateExamplesFromScenariosUseCase generateExamples)
{
    public void Handle(GenerateExamplesFromScenariosCommand command)
    {
        ScenarioFileBounds.Bounded(command.Features);
        rights.RequireChangeOf(command.TeamSpaceId, command.Contract);
        generateExamples.Generate(command);
    }
}
