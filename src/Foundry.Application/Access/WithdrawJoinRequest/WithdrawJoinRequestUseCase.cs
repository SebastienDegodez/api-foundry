using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Handles <see cref="WithdrawJoinRequestCommand"/> (A2.10): the person takes back their own request alone, while it waits for an answer.</summary>
public sealed class WithdrawJoinRequestUseCase(IJoinRequestJournalGateway journal, IPersonSignedIn signedIn, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(WithdrawJoinRequestCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireInternalUser();
        var person = JoiningPerson.Of(signedIn);
        var address = person.RequireAddress();
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(requests => requests.Withdraw(command.Request, address, new RoleTrace(person.Login, clock.GetUtcNow())), budget.Token);
    }
}
