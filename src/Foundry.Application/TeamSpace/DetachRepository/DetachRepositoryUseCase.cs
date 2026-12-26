using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Handles <see cref="DetachRepositoryCommand"/> (A2.8, principle 7): for an administrator of the instance alone, asked before what
/// they typed is read. What the settings of the instance bind is refused (<see cref="SpaceRepositories.Detach"/>). The partners that would
/// no longer read an API left without owner must all have been confirmed (A4.2), read just before the journal records the decision: an
/// API opened at that very moment is not asked about. From the next request on, the space neither reads the repository nor owns the APIs imported from it alone.
/// </summary>
public sealed class DetachRepositoryUseCase(IRepositoryJournalGateway journal, IPartnerAccess partners, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(DetachRepositoryCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        var asked = command.Typed.Read();
        var trace = new RepositoryTrace(command.Person, clock.GetUtcNow());
        var lost = await LostWithoutAsync(asked, cancellationToken);
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(command.Id, held =>
        {
            var detached = held.Detach(asked, trace);
            command.Read.RequireAll(lost);
            return detached;
        }, budget.Token);
    }

    private async Task<IReadOnlyList<LostPartnerAccess>> LostWithoutAsync(SpaceRepository detached, CancellationToken cancellationToken)
    {
        var after = (await journal.ReadAsync(cancellationToken)).OwnersWithout(detached);
        return await partners.LostUnderAsync(after.OwnerOf, (await journal.AssignmentsAsync(cancellationToken)).InForce(), cancellationToken);
    }
}
