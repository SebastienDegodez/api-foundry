using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="CreateTeamSpaceCommand"/> (A2.2, principle 7): for an administrator of the instance alone, asked before what
/// they typed is read. The identifier must be one no space has, whatever it was born from (<see cref="KnownSpaces"/>), and not a
/// reserved one; the journal admits the decision again when it keeps it. It gives nobody a role: the space opens to the group
/// or the person then named in it, and, as every space, to the group of its own name.
/// </summary>
public sealed class CreateTeamSpaceUseCase(ISpaceJournalGateway journal, IExistingSpaces existing, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(CreateTeamSpaceCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        var (id, (identifier, name), person) = command;
        var asked = NamedSpace.Typed(identifier, name).Creatable(existing.Reserved());
        var known = KnownSpaces.Of(await journal.ReadAsync(cancellationToken), await existing.ReadAsync(cancellationToken), authorization);
        var created = known.Create(asked, new RoleTrace(person, clock.GetUtcNow()));
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(id, created, budget.Token);
    }
}
