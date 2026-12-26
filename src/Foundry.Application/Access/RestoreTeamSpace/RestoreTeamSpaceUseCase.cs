using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="RestoreTeamSpaceCommand"/> (A2.2, principle 7): for an administrator of the instance alone, asked before what they
/// typed is read. From the next request on, the roles, the rights and the repositories of the space take effect again as they are noted; the
/// requests and the claims its archiving closed do not come back.
/// </summary>
public sealed class RestoreTeamSpaceUseCase(ISpaceArchiveJournalGateway journal, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(RestoreTeamSpaceCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        var space = TeamSpaceId.IsTeamSpace(command.Space) ? new TeamSpaceId(command.Space!) : throw new SpaceIdentifierUnreadableException();
        var trace = new RoleTrace(command.Person, clock.GetUtcNow());
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(command.Id, (archives, _) => archives.Restore(space, trace), budget.Token);
    }
}
