using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="ProposeRepositoryContractExamplesCommand"/> (E1.1) under the API ownership rule: the contract is read
/// as the team may read it (<see cref="RetrieveRepositoryContractUseCase"/>: a repository its settings do not list is
/// refused as absent), then a repository an administrator bound to another team is refused with
/// <c>RepositoryOwnedByAnotherTeam</c>, whatever the team's own settings list; the examples are proposed otherwise
/// (<see cref="ProposeContractExamplesUseCase"/>, which also checks the owner Microcks gives the API).
/// </summary>
public sealed class ProposeRepositoryContractExamplesUseCase(
    IdentifyRepositoryOwnerUseCase owners,
    RetrieveRepositoryContractUseCase contracts,
    ProposeContractExamplesUseCase proposeExamples)
{
    public void Handle(ProposeRepositoryContractExamplesCommand command)
    {
        var contract = contracts.Handle(new RetrieveRepositoryContractQuery(command.TeamSpaceId, command.Location));
        var repository = command.Location.Branch.Repository;
        owners.Identify(repository).RequireChangeBy(command.TeamSpaceId, repository);
        proposeExamples.Handle(new GenerateExamplesCommand(command.ProposalId, command.TeamSpaceId, contract, command.Techniques, command.AiRegeneration));
    }
}
