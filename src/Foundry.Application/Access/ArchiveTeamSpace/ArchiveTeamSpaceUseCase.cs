using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="ArchiveTeamSpaceCommand"/> (A2.2, principle 7): for an administrator of the instance alone, asked before what they
/// typed is read. The space must be one Foundry knows, whatever it was born from, and own no API: these are told from the catalogue read just
/// before and from the assignments held while the decision is recorded. From the next request on, nothing of the space is served; what it holds
/// is kept for a restoration, but what was asked of it, which closes for good.
/// </summary>
public sealed class ArchiveTeamSpaceUseCase(
    ISpaceArchiveJournalGateway journal, IKnownTeamSpaces spaces, IApisToTransfer apis, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(ArchiveTeamSpaceCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        var space = TeamSpaceId.IsTeamSpace(command.Space) ? new TeamSpaceId(command.Space!) : throw new SpaceIdentifierUnreadableException();
        if (!(await journal.ReadAsync(cancellationToken)).Now().Contain(space) && !await spaces.KnowsAsync(space, cancellationToken))
        {
            throw new SpaceUnknownException(space);
        }

        var trace = new RoleTrace(command.Person, clock.GetUtcNow());
        var owned = await apis.ReadAsync(authorization.TeamSpaces(), cancellationToken);
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.ArchiveAsync(command.Id, (archives, assigned) => archives.Archive(space, owned(space, assigned), trace), budget.Token);
    }
}
