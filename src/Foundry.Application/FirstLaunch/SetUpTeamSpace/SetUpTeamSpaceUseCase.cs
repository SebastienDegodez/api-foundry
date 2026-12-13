using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.FirstLaunch;

/// <summary>
/// Records the choices of the first launch in the caller's team folder (E5.6), after journaling who ran it (§11 Audit): a
/// run is never written without its line, and a journal that cannot be written stops the run. It changes nothing it
/// answers: the caller reads the space as it now stands (<see cref="RetrieveTeamSetupUseCase"/>). Refused with <see cref="TeamSpaceConfiguredInRepositoryException"/> for a team space configured in its
/// repository, and with <see cref="RepositoryNotReachedException"/> for a repository outside those an administrator bound to the
/// team space (§11 Isolation); nothing is recorded then. A team space set up by a first launch may run it again.
/// </summary>
public sealed class SetUpTeamSpaceUseCase(ITeamSetupsGateway setups, ITeamBindings bindings, ISetupJournalGateway journal)
{
    public void SetUp(SetUpTeamSpaceCommand command)
    {
        var setup = command.Setup;
        setups.State(command.TeamSpaceId).RequireSetupAllowed();
        bindings.RepositoriesOf(command.TeamSpaceId).RequireCovers(setup.Contracts.Repository);
        journal.Record(command.TeamSpaceId, command.Author, setup);
        setups.Record(command.TeamSpaceId, setup);
    }
}
