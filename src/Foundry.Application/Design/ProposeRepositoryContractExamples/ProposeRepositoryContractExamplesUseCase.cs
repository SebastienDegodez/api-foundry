using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="ProposeRepositoryContractExamplesCommand"/> (E1.1) under the API ownership rule: the contract is read
/// as the team may read it (a repository its settings do not list is refused as absent, see
/// <see cref="ContractDocument.OfRepository"/>), then a repository an administrator bound to another team is refused with
/// <c>RepositoryOwnedByAnotherTeam</c>, whatever the team's own settings list; the examples are proposed otherwise
/// (<see cref="ProposeContractExamplesUseCase"/>, which also checks the owner Microcks gives the API).
/// </summary>
public sealed class ProposeRepositoryContractExamplesUseCase(
    IRepositoryOwners owners,
    ITeamRepositoryReads reads,
    IRepositoryContractsGateway repositories,
    ProposeContractExamplesUseCase proposeExamples)
{
    public void Handle(ProposeRepositoryContractExamplesCommand command)
    {
        var repository = command.Location.Branch.Repository;
        var reaches = reads.SettingsOf(command.TeamSpaceId).Reaches(repository, () => reads.BoundTo(command.TeamSpaceId));
        var contract = ContractDocument.OfRepository(command.Location, reaches ? repositories.ContractAt(command.Location) : null);
        owners.OwnerOf(repository).RequireChangeBy(command.TeamSpaceId, repository);
        proposeExamples.Handle(new GenerateExamplesCommand(command.ProposalId, command.TeamSpaceId, contract, command.Techniques, command.AiRegeneration));
    }
}
