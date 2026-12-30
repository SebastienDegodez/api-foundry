using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="DecideSpaceRoleCommand"/> (A2.2, principle 7): an agent must have been given the roles of its space to administer
/// (<see cref="IUserAuthorization.RequireGivenToAdminister"/>); the caller manages the members of the team space
/// (<see cref="SpaceMembers.RequireManagement"/>). The role in force again records nothing; any other choice appends
/// one decision to the journal, by the person, dated by the clock.
/// </summary>
public sealed class DecideSpaceRoleUseCase(IRoleJournalGateway journal, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(DecideSpaceRoleCommand command, CancellationToken cancellationToken)
    {
        var (id, space, (holder, role), person) = command;
        authorization.RequireGivenToAdminister(null);
        SpaceMembers.RequireManagement(authorization, space);
        var roles = await journal.ReadAsync(space, cancellationToken);
        if (roles.Decide(holder, role, new RoleTrace(person, clock.GetUtcNow())) is not { } decision)
        {
            return;
        }

        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(space, id, decision, budget.Token);
    }
}
