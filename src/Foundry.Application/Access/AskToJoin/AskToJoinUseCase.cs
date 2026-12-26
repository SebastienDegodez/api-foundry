using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="AskToJoinCommand"/> (A2.10): for a person signed in to the web page whose address their provider verified, in a team space
/// Foundry knows where neither they nor one of their groups has a role. The administrators who answer are not told: they read it in « Droits ».
/// </summary>
public sealed class AskToJoinUseCase(
    IJoinRequestJournalGateway journal, IJoinableSpaces joinable, IPersonSignedIn signedIn, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(AskToJoinCommand command, CancellationToken cancellationToken)
    {
        var (id, space) = command;
        var person = JoiningPerson.Of(signedIn);
        var request = new JoinRequest(id, new JoinWish(space, person.RequireAddress()));
        if (authorization.TeamSpaces().Contains(space))
        {
            throw new AlreadyInTeamSpaceException(space);
        }

        (await joinable.ReadAsync(cancellationToken)).Require(space);
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(requests => requests.Ask(request, new RoleTrace(person.Login, clock.GetUtcNow())), budget.Token);
    }
}
