using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="RefuseJoinRequestCommand"/> (A2.11): a person signed in to the web page (<see cref="JoinAnswers.RequirePerson"/>) who manages the members of
/// the team space (<see cref="JoinAnswers.RequireAnswerable"/>) refuses. The person reads that it is refused, not by whom, and may ask again.
/// </summary>
public sealed class RefuseJoinRequestUseCase(IJoinRequestJournalGateway journal, IPersonSignedIn signedIn, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(RefuseJoinRequestCommand command, CancellationToken cancellationToken)
    {
        var (request, person) = command;
        JoinAnswers.RequirePerson(signedIn);
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(requests =>
        {
            JoinAnswers.RequireAnswerable(requests, request, authorization);
            return requests.Refuse(request, new RoleTrace(person, clock.GetUtcNow()));
        }, budget.Token);
    }
}
