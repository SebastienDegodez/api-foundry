using Foundry.Application.Access;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Access;

/// <summary>The journal of the roles, which takes no decision on a team space archived (A2.2): restored, everyone has the role they had.</summary>
internal sealed class RolesOfOpenSpaces(IRoleJournalGateway roles, IArchivedSpaces archives) : IRoleJournalGateway
{
    public Task<SpaceRoles> ReadAsync(TeamSpaceId space, CancellationToken cancellationToken) => roles.ReadAsync(space, cancellationToken);

    public async Task RecordAsync(TeamSpaceId space, RoleDecisionId id, RoleDecision decision, CancellationToken cancellationToken)
    {
        if ((await archives.ReadAsync(cancellationToken).ConfigureAwait(false)).Contain(space))
        {
            throw new SpaceUnknownException(space);
        }

        await roles.RecordAsync(space, id, decision, cancellationToken).ConfigureAwait(false);
    }
}
