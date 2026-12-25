using Foundry.Application.Shared;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Handles <see cref="AttachRepositoryCommand"/> (A2.8, principle 7): for an administrator of the instance alone, asked before what
/// they typed is read. The space must be one Foundry knows; a repository other spaces own asks for their confirmation, decided
/// when the journal records it (<see cref="SpaceRepositories.Attach"/>). From the next request on, the space owns the APIs imported
/// from the repository, and reads it once its own settings name it.
/// </summary>
public sealed class AttachRepositoryUseCase(IRepositoryJournalGateway journal, IKnownTeamSpaces spaces, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(AttachRepositoryCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        var asked = command.Typed.Read();
        if (!await spaces.KnowsAsync(asked.Space, cancellationToken))
        {
            throw new AttachedSpaceUnknownException(asked.Space.Value);
        }

        var trace = new RepositoryTrace(command.Person, clock.GetUtcNow());
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(command.Id, held => held.Attach(asked, command.Confirmed, trace), budget.Token);
    }
}
