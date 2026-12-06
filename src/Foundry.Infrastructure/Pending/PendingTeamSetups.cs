using Foundry.Application.FirstLaunch;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Infrastructure.Pending;

/// <summary>
/// Stands for the journal of the first launches (Java's <c>FileSetupJournal</c>, not ported yet). Fails closed: nothing is
/// recorded, every call is <see cref="AdapterNotPortedException"/> (501).
/// </summary>
public sealed class PendingTeamSetups : ISetupJournalGateway
{
    public void Record(TeamSpaceId teamSpaceId, SetupAuthor author, TeamSetup setup) => throw NotPorted();

    private static AdapterNotPortedException NotPorted() => new("first launch of the team spaces");
}
