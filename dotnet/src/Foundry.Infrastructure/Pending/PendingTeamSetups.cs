using Foundry.Application.FirstLaunch;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Infrastructure.Pending;

/// <summary>
/// Stands for the first launch of each team space in its team folder and for its journal (Java's
/// <c>FileSystemTeamSetups</c> and <c>FileSetupJournal</c>, not ported yet). Fails closed: nothing is read, nothing is
/// recorded, every call is <see cref="AdapterNotPortedException"/> (501).
/// </summary>
public sealed class PendingTeamSetups : ITeamSetupsGateway, ISetupJournalGateway
{
    public SetupState State(TeamSpaceId teamSpaceId) => throw NotPorted();

    public TeamSetup? Setup(TeamSpaceId teamSpaceId) => throw NotPorted();

    public void Record(TeamSpaceId teamSpaceId, TeamSetup setup) => throw NotPorted();

    public void Record(TeamSpaceId teamSpaceId, SetupAuthor author, TeamSetup setup) => throw NotPorted();

    private static AdapterNotPortedException NotPorted() => new("first launch of the team spaces");
}
