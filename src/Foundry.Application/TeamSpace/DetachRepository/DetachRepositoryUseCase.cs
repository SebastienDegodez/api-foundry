using Foundry.Application.Shared;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Handles <see cref="DetachRepositoryCommand"/> (A2.8, principle 7): for an administrator of the instance alone, asked before what
/// they typed is read. What the settings of the instance bind is refused (<see cref="SpaceRepositories.Detach"/>). From the next
/// request on, the space neither reads the repository nor owns the APIs imported from it alone.
/// </summary>
public sealed class DetachRepositoryUseCase(IRepositoryJournalGateway journal, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(DetachRepositoryCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        var asked = command.Typed.Read();
        var trace = new RepositoryTrace(command.Person, clock.GetUtcNow());
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(command.Id, held => held.Detach(asked, trace), budget.Token);
    }
}
