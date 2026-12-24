using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="DecideApiRightCommand"/> (A2.2, principle 7): the caller manages the members of the team space
/// (<see cref="SpaceMembers.RequireManagement"/>) and gives a right on an API the team space owns, else
/// <see cref="ApiNotOwnedBySpaceException"/>; a right is withdrawn whatever became of the API. The right already given records nothing;
/// any other choice appends one decision to the journal, by the person, dated by the clock.
/// </summary>
public sealed class DecideApiRightUseCase(IApiRightJournalGateway journal, ISpaceApis apis, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(DecideApiRightCommand command, CancellationToken cancellationToken)
    {
        var (id, space, (on, right), person) = command;
        SpaceMembers.RequireManagement(authorization, space);
        if (right is not null)
        {
            await OwnedBySpace.RequireAsync(apis, authorization, space, on.Api, cancellationToken);
        }

        var given = await journal.ReadAsync(space, cancellationToken);
        if (given.Decide(on, right, new RoleTrace(person, clock.GetUtcNow())) is not { } decision)
        {
            return;
        }

        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(space, id, decision, budget.Token);
    }
}
