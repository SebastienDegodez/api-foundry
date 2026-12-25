using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="AcceptJoinRequestCommand"/> (A2.11, principle 7): a person signed in to the web page (<see cref="JoinAnswers.RequirePerson"/>) who
/// manages the members of the team space (<see cref="JoinAnswers.RequireAnswerable"/>) gives there any role they could give directly. The decision joins the journal of the roles,
/// by the caller, dated by the clock. A space Foundry no longer knows opens to nobody.
/// </summary>
public sealed class AcceptJoinRequestUseCase(
    IJoinRequestJournalGateway journal, IJoinableSpaces joinable, IPersonSignedIn signedIn, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(AcceptJoinRequestCommand command, CancellationToken cancellationToken)
    {
        var (id, request, role, person) = command;
        JoinAnswers.RequirePerson(signedIn);
        var known = await joinable.ReadAsync(cancellationToken);
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.AcceptAsync(id, requests =>
        {
            JoinAnswers.RequireAnswerable(requests, request, authorization);
            var accepted = requests.Accept(request, role ?? JoinRequests.ProposedRole, new RoleTrace(person, clock.GetUtcNow()));
            known.Require(accepted.Space);
            return accepted;
        }, budget.Token);
    }
}
