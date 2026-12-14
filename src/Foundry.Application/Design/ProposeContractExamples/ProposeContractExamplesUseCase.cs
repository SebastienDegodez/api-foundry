using Foundry.Application.Shared.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="GenerateExamplesCommand"/> for a contract the team brings (an uploaded file, E1.1) under the API
/// ownership rule: refused with <c>ApiOwnedByAnotherTeam</c> when Microcks holds that API and another team owns it
/// (<see cref="IOwnedApis"/>, read through <see cref="IExampleGenerationSources"/>); generated otherwise.
/// </summary>
public sealed class ProposeContractExamplesUseCase(IExampleGenerationSources sources, IExampleGapFilling gaps, IProposalSubmissions submissions)
{
    public void Handle(GenerateExamplesCommand command)
    {
        sources.Owned().RequireChangeOf(command.TeamSpaceId, command.Contract);
        ExampleGenerations.Generate(command, sources, gaps, submissions);
    }
}
