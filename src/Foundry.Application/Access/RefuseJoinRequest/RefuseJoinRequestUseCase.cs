using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="RefuseJoinRequestCommand"/> (A2.11): the caller manages the members of the team space (<see cref="JoinAnswers.RequireAnswerable"/>).
/// The person reads that it is refused, not by whom, and may ask again.
/// </summary>
public sealed class RefuseJoinRequestUseCase(IJoinRequestJournalGateway journal, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(RefuseJoinRequestCommand command, CancellationToken cancellationToken)
    {
        var (request, person) = command;
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(requests =>
        {
            JoinAnswers.RequireAnswerable(requests, request, authorization);
            return requests.Refuse(request, new RoleTrace(person, clock.GetUtcNow()));
        }, budget.Token);
    }
}
