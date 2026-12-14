using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="ProposeRepositoryContractExamplesCommand"/> (E1.1) under the API ownership rule: the contract is read
/// as the team may read it (a repository its settings do not list is refused as absent, see
/// <see cref="ContractDocument.OfRepository"/>), then a repository an administrator bound to another team is refused with
/// <c>RepositoryOwnedByAnotherTeam</c>, whatever the team's own settings list; the contract is then checked against the owner
/// Microcks gives the API (<c>ApiOwnedByAnotherTeam</c>), and the examples are proposed otherwise.
/// </summary>
public sealed class ProposeRepositoryContractExamplesUseCase(IExampleGenerationSources sources, IExampleGapFilling gaps, IProposalSubmissions submissions)
{
    public void Handle(ProposeRepositoryContractExamplesCommand command)
    {
        var repository = command.Location.Branch.Repository;
        var reaches = sources.TeamReads().SettingsOf(command.TeamSpaceId).Reaches(repository, () => sources.TeamReads().BoundTo(command.TeamSpaceId));
        var contract = ContractDocument.OfRepository(command.Location, reaches ? sources.Repositories().ContractAt(command.Location) : null);
        sources.Owners().OwnerOf(repository).RequireChangeBy(command.TeamSpaceId, repository);
        sources.Owned().RequireChangeOf(command.TeamSpaceId, contract);
        ExampleGenerations.Generate(
            new GenerateExamplesCommand(command.ProposalId, command.TeamSpaceId, contract, command.Techniques, command.AiRegeneration),
            sources, gaps, submissions);
    }
}
