using Foundry.Application.Shared;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Records the choices of the first launch in the caller's team folder (E5.6), after journaling who ran it (§11 Audit): a
/// run is never written without its line, and a journal that cannot be written stops the run. It changes nothing it
/// answers: the caller reads the space as it now stands (<see cref="RetrieveTeamSetupUseCase"/>). Refused with <see cref="TeamSpaceConfiguredInRepositoryException"/> for a team space configured in its
/// repository, and with <see cref="Foundry.Domain.SharedKernel.RepositoryNotReachedException"/> for a repository outside those an administrator bound to the
/// team space (§11 Isolation); nothing is recorded then. A team space set up by a first launch may run it again.
/// A user who may change the team space runs the first one; running it again changes settings already made, which asks
/// « Team context: Manage » (<see cref="ContextManagementMissingException"/>, A2.2).
/// </summary>
public sealed class SetUpTeamSpaceUseCase(
    ITeamSetupsGateway setups, ITeamBindings bindings, ISetupJournalGateway journal, IUserAuthorization user)
{
    public async Task SetUpAsync(SetUpTeamSpaceCommand command, CancellationToken cancellationToken)
    {
        user.RequireChange(command.TeamSpaceId);
        var setup = command.Setup;
        var state = await setups.StateAsync(command.TeamSpaceId, cancellationToken);
        state.RequireSetupAllowed();
        if (!state.IsFirstLaunch())
        {
            user.RequireContextManagement(command.TeamSpaceId);
        }

        (await bindings.RepositoriesOfAsync(command.TeamSpaceId, cancellationToken)).RequireCovers(setup.Contracts.Repository);
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(command.TeamSpaceId, command.Author, setup, cancellationToken);
        await setups.RecordAsync(command.TeamSpaceId, setup, budget.Token);
    }
}
