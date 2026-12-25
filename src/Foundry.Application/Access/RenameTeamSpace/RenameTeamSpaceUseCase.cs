using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="RenameTeamSpaceCommand"/> (A2.2, principle 7): for an administrator of the instance alone, asked before what
/// they typed is read. Any space Foundry knows takes a name, created here or born elsewhere; the one it has already records
/// nothing. The identifier, the addresses, the APIs and the roles stay as they are.
/// </summary>
public sealed class RenameTeamSpaceUseCase(ISpaceJournalGateway journal, IExistingSpaces existing, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(RenameTeamSpaceCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        var (id, (identifier, name), person) = command;
        var asked = NamedSpace.Typed(identifier, name);
        var known = KnownSpaces.Of(await journal.ReadAsync(cancellationToken), await existing.ReadAsync(cancellationToken), authorization);
        if (known.Rename(asked, new RoleTrace(person, clock.GetUtcNow())) is not { } renamed)
        {
            return;
        }

        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(id, renamed, budget.Token);
    }
}
