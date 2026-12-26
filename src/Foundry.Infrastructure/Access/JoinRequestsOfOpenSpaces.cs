using Foundry.Application.Access;
using Foundry.Application.Shared;
using Foundry.Domain.Access;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The requests to join the team spaces, those made before a space was archived closed for good (A2.2): they wait for nobody, are neither
/// answered nor taken back, and do not come back once it is restored. What <paramref name="requests"/> records stays whole.
/// </summary>
internal sealed class JoinRequestsOfOpenSpaces(IJoinRequestJournalGateway requests, IArchivedSpaces archives) : IJoinRequestJournalGateway
{
    public async Task<JoinRequests> ReadAsync(CancellationToken cancellationToken) =>
        (await requests.ReadAsync(cancellationToken).ConfigureAwait(false)).Archiving(await archives.ReadAsync(cancellationToken).ConfigureAwait(false));

    // Read just before the lock: a space archived meanwhile counts one archiving more than what is recorded, which is then closed.
    public async Task RecordAsync(Func<JoinRequests, JoinEntry> decide, CancellationToken cancellationToken)
    {
        var archived = await archives.ReadAsync(cancellationToken).ConfigureAwait(false);
        await requests.RecordAsync(held => decide(held.Archiving(archived)), cancellationToken).ConfigureAwait(false);
    }

    public async Task AcceptAsync(RoleDecisionId id, Func<JoinRequests, JoinAcceptance> decide, CancellationToken cancellationToken)
    {
        var archived = await archives.ReadAsync(cancellationToken).ConfigureAwait(false);
        await requests.AcceptAsync(id, held => decide(held.Archiving(archived)), cancellationToken).ConfigureAwait(false);
    }
}
