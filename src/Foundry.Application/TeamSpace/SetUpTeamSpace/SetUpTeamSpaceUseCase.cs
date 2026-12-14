using Foundry.Application.Shared;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Records the choices of the first launch in the caller's team folder (E5.6), after journaling who ran it (§11 Audit): a
/// run is never written without its line, and a journal that cannot be written stops the run. It changes nothing it
/// answers: the caller reads the space as it now stands (<see cref="RetrieveTeamSetupUseCase"/>). Refused with <see cref="TeamSpaceConfiguredInRepositoryException"/> for a team space configured in its
/// repository, and with <see cref="Foundry.Domain.SharedKernel.RepositoryNotReachedException"/> for a repository outside those an administrator bound to the
/// team space (§11 Isolation); nothing is recorded then. A team space set up by a first launch may run it again.
/// </summary>
public sealed class SetUpTeamSpaceUseCase(ITeamSetupsGateway setups, ITeamBindings bindings, ISetupJournalGateway journal)
{
    public async Task SetUpAsync(SetUpTeamSpaceCommand command, CancellationToken cancellationToken)
    {
        var setup = command.Setup;
        (await setups.StateAsync(command.TeamSpaceId, cancellationToken)).RequireSetupAllowed();
        bindings.RepositoriesOf(command.TeamSpaceId).RequireCovers(setup.Contracts.Repository);
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(command.TeamSpaceId, command.Author, setup, cancellationToken);
        await setups.RecordAsync(command.TeamSpaceId, setup, budget.Token);
    }
}
