using Foundry.Application.Shared.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="GenerateExamplesCommand"/> for a contract the team brings (an uploaded file, E1.1) under the API
/// ownership rule: refused with <c>ApiOwnedByAnotherTeam</c> when Microcks holds that API and another team owns it
/// (<see cref="ApiChangeRights"/>); generated otherwise.
/// </summary>
public sealed class ProposeContractExamplesUseCase(ApiChangeRights rights, GenerateExamplesUseCase generateExamples)
{
    public void Handle(GenerateExamplesCommand command)
    {
        rights.RequireChangeOf(command.TeamSpaceId, command.Contract);
        generateExamples.Generate(command);
    }
}
