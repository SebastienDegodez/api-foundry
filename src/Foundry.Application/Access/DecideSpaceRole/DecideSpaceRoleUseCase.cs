using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="DecideSpaceRoleCommand"/> (A2.2, principle 7): the caller administers the instance
/// (<see cref="IUserAuthorization.RequireAdministrator"/>). The role in force again records nothing; any other choice appends
/// one decision to the journal, by the person, dated by the clock.
/// </summary>
public sealed class DecideSpaceRoleUseCase(IRoleJournalGateway journal, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(DecideSpaceRoleCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        authorization.RequireAdministrator();
        var (id, space, (group, role), person) = command;
        var roles = await journal.ReadAsync(space, cancellationToken);
        if (roles.Decide(group, role, new RoleTrace(person, clock.GetUtcNow())) is not { } decision)
        {
            return;
        }

        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(space, id, decision, budget.Token);
    }
}
