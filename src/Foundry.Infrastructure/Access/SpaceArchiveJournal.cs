using System.Data.Common;
using Foundry.Application.Access;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The journal of the archiving of the team spaces (A2.2), read again on every call, so that a decision holds from the next request on,
/// whichever replica serves it; and the one answer to « is this space archived » (<see cref="IArchivedSpaces"/>). A journal that cannot be read
/// answers nobody, since an archiving could be missing from it; the operator is told once, until it is read again.
/// </summary>
internal sealed class SpaceArchiveJournal(ISpaceArchiveLines lines, Action<string>? tell = null) : ISpaceArchiveJournalGateway, IArchivedSpaces
{
    private const string Source = "the journal of the archived team spaces";
    private const string Stopped = "No team space is opened, archived or restored";

    private readonly UnreadSources unread = new(tell ?? StoreFiles.Warn, Stopped);

    async Task<ArchivedSpaces> IArchivedSpaces.ReadAsync(CancellationToken cancellationToken) => (await ReadAsync(cancellationToken).ConfigureAwait(false)).Now();

    public Task<SpaceArchives> ReadAsync(CancellationToken cancellationToken) =>
        ReadableAsync(async () => SpaceArchiveLines.DecisionsOf(await lines.ReadAsync(cancellationToken).ConfigureAwait(false)));

    public Task RecordAsync(RoleDecisionId id, Func<SpaceArchives, AssignedApis, SpaceArchiveDecision> decide, CancellationToken cancellationToken) => ReadableAsync(async () =>
    {
        await lines.AppendAsync(id.Text, kept => SpaceArchiveLines.Keep(kept.Archives, id) ? null : LineOf(id, kept, decide), cancellationToken).ConfigureAwait(false);
        return true;
    });

    private static string LineOf(RoleDecisionId id, KeptArchiveLines kept, Func<SpaceArchives, AssignedApis, SpaceArchiveDecision> decide)
    {
        var archives = SpaceArchiveLines.DecisionsOf(kept.Archives);
        return SpaceArchiveLines.LineOf(id, decide(archives, AssignmentLines.DecisionsOf(kept.Assignments).Archiving(archives.Now()).InForce()));
    }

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
            throw new ArchivedSpacesUnreadableException(error);
        }
    }
}
