using System.Data.Common;
using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The journal of the requests to join the team spaces (A2.10), read again on every call with that of the roles, so that a role given closes a
/// request from the next reading on, whichever replica gave it. One that cannot be read answers nobody
/// (<see cref="JoinRequestsUnreadableException"/>); the operator is told once, until it is read again.
/// </summary>
internal sealed class JoinRequestJournal(IJoinRequestLines lines, Action<string>? tell = null) : IJoinRequestJournalGateway
{
    private const string Source = "the journal of the requests to join the team spaces, or that of the roles,";
    private const string Stopped = "No request to join a team space is made nor answered";

    private readonly UnreadSources unread = new(tell ?? StoreFiles.Warn, Stopped);

    public Task<JoinRequests> ReadAsync(CancellationToken cancellationToken) =>
        ReadableAsync(async () => RequestsOf(await lines.ReadAsync(cancellationToken).ConfigureAwait(false)));

    public Task RecordAsync(Func<JoinRequests, JoinEntry> decide, CancellationToken cancellationToken) => ReadableAsync(async () =>
    {
        await lines.AppendAsync(kept => JoinRequestLines.LineOf(decide(RequestsOf(kept))), cancellationToken).ConfigureAwait(false);
        return true;
    });

    public Task AcceptAsync(RoleDecisionId id, Func<JoinRequests, JoinAcceptance> decide, CancellationToken cancellationToken) => ReadableAsync(async () =>
    {
        await lines.GiveAsync(id, kept => decide(RequestsOf(kept)), cancellationToken).ConfigureAwait(false);
        return true;
    });

    private static JoinRequests RequestsOf(KeptJoinLines kept) => JoinRequests.Of(kept.Requests.Select(JoinRequestLines.EntryOf), RoleLines.AllRolesOf(kept.Roles));

    private async Task<T> ReadableAsync<T>(Func<Task<T>> read)
    {
        try
        {
            var answer = await read().ConfigureAwait(false);
            unread.Forget(Source);
            return answer;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException or DbException)
        {
            unread.Tell(Source, error.Message);
            throw new JoinRequestsUnreadableException(error);
        }
    }
}
