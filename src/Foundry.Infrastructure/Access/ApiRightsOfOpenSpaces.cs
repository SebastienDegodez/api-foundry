using Foundry.Application.Access;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The journal of the rights on single APIs as a person decides them: nothing changes in a team space archived (A2.2), so that it comes back
/// with the rights it gave. The rights an API assigned elsewhere takes with it (A4.1) are withdrawn in <paramref name="rights"/> itself.
/// </summary>
internal sealed class ApiRightsOfOpenSpaces(IApiRightJournalGateway rights, IArchivedSpaces archives) : IApiRightJournalGateway
{
    public Task<ApiRights> ReadAsync(TeamSpaceId space, CancellationToken cancellationToken) => rights.ReadAsync(space, cancellationToken);

    public async Task RecordAsync(TeamSpaceId space, RoleDecisionId id, ApiRightDecision decision, CancellationToken cancellationToken)
    {
        (await archives.ReadAsync(cancellationToken).ConfigureAwait(false)).RequireOpen(space);
        await rights.RecordAsync(space, id, decision, cancellationToken).ConfigureAwait(false);
    }
}
