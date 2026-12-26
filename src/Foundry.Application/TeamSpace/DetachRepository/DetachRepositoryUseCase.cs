using Foundry.Application.Shared;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Handles <see cref="DetachRepositoryCommand"/> (A2.8, principle 7): for an administrator of the instance alone, asked before what
/// they typed is read. What the settings of the instance bind is refused (<see cref="SpaceRepositories.Detach"/>). The partners that would
/// no longer read an API left without owner must all have been confirmed (A4.2): who owns what is told under the lock of the journal, so that of two repositories of one API detached at
/// once, the second asks; what is open and assigned is read just before, so that an API opened, or whose assignment is withdrawn, at that very moment is not asked about. From the next request on, the space neither reads the repository nor owns the APIs imported from it alone.
/// </summary>
public sealed class DetachRepositoryUseCase(IRepositoryJournalGateway journal, IPartnerAccess partners, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(DetachRepositoryCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        var asked = command.Typed.Read();
        var trace = new RepositoryTrace(command.Person, clock.GetUtcNow());
        var lost = await partners.ReadAsync(cancellationToken);
        var assigned = (await journal.AssignmentsAsync(cancellationToken)).InForce();
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(command.Id, held =>
        {
            var detached = held.Detach(asked, trace);
            command.Read.RequireAll(lost(held.OwnersWithout(asked).OwnerOf, assigned));
            return detached;
        }, budget.Token);
    }
}
