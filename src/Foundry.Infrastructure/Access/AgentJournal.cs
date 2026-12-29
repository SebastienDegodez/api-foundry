using System.Data.Common;
using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The journal of the agents (A6.5), read again on every call, so that what a person gives or takes back counts from the next one on, whichever
/// replica serves it. While it cannot be read, no agent does anything (<see cref="AgentConnectionsUnreadableException"/>); the operator is told
/// once, until it is read again.
/// </summary>
internal sealed class AgentJournal(IAgentLines lines, Action<string>? tell = null) : IAgentConnectionJournalGateway
{
    private const string Source = "the journal of the agents";
    private const string Stopped = "Agents are refused, and none is connected";

    private readonly UnreadSources unread = new(tell ?? StoreFiles.Warn, Stopped);

    public Task<AgentConnections> ReadAsync(CancellationToken cancellationToken) =>
        ReadableAsync(async () => AgentsOf(await lines.ReadAsync(cancellationToken).ConfigureAwait(false)));

    public Task RecordAsync(RoleDecisionId id, Func<AgentConnections, AgentEntry?> decide, CancellationToken cancellationToken) => ReadableAsync(async () =>
    {
        await lines.AppendAsync(kept => decide(AgentsOf(kept)) is { } entry ? AgentLines.LineOf(id, entry) : null, cancellationToken).ConfigureAwait(false);
        return true;
    });

    private static AgentConnections AgentsOf(IEnumerable<string> kept) => AgentConnections.Of(kept.Select(AgentLines.EntryOf));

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
            throw new AgentConnectionsUnreadableException(error);
        }
    }
}
