using System.Data.Common;
using Foundry.Application.Access;
using Foundry.Application.Shared;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The journal of the archiving of the team spaces (A2.2), read again on every call, so that a decision holds from the next request on,
/// whichever replica serves it; and the one answer to « is this space archived » (<see cref="IArchivedSpaces"/>). A journal that cannot be read
/// answers nobody, since an archiving could be missing from it; the operator is told once, until it is read again. That of the assignments
/// of the APIs stops the archivings alone, and is told under its own name.
/// </summary>
internal sealed class SpaceArchiveJournal(ISpaceArchiveLines lines, Action<string>? tell = null) : ISpaceArchiveJournalGateway, IArchivedSpaces
{
    private const string Source = "the journal of the archived team spaces";
    private const string Stopped = "No team space is opened, archived or restored";

    private const string Assignments = "the journal of the assignments of the APIs";
    private const string NotArchived = "No team space is archived";

    private readonly UnreadSources unread = new(tell ?? StoreFiles.Warn, Stopped);
    private readonly UnreadSources unreadAssignments = new(tell ?? StoreFiles.Warn, NotArchived);

    async Task<ArchivedSpaces> IArchivedSpaces.ReadAsync(CancellationToken cancellationToken) => (await ReadAsync(cancellationToken).ConfigureAwait(false)).Now();

    public Task<SpaceArchives> ReadAsync(CancellationToken cancellationToken) =>
        ReadableAsync(async () => SpaceArchiveLines.DecisionsOf(await lines.ReadAsync(cancellationToken).ConfigureAwait(false)));

    public async Task ArchiveAsync(RoleDecisionId id, Func<SpaceArchives, AssignedApis, SpaceArchiveDecision> decide, CancellationToken cancellationToken)
    {
        try
        {
            await ReadableAsync(() => DoneAsync(lines.AppendAsync(id.Text, kept => LineOf(id, kept.Archives, archives => decide(archives, AssignedIn(kept, archives))), cancellationToken)))
                .ConfigureAwait(false);
            unreadAssignments.Forget(Assignments);
        }
        catch (UnreadAssignmentsException error)
        {
            unreadAssignments.Tell(Assignments, error.Message);
            throw new ApiAssignmentsUnreadableException(error);
        }
    }

    public Task RestoreAsync(RoleDecisionId id, Func<SpaceArchives, SpaceArchiveDecision> decide, CancellationToken cancellationToken) =>
        ReadableAsync(() => DoneAsync(lines.AppendAloneAsync(id.Text, kept => LineOf(id, kept, decide), cancellationToken)));

    private static string? LineOf(RoleDecisionId id, IReadOnlyList<string> kept, Func<SpaceArchives, SpaceArchiveDecision> decide) =>
        SpaceArchiveLines.Keep(kept, id) ? null : SpaceArchiveLines.LineOf(id, decide(SpaceArchiveLines.DecisionsOf(kept)));

    private static AssignedApis AssignedIn(KeptArchiveLines kept, SpaceArchives archives)
    {
        try
        {
            return AssignmentLines.DecisionsOf(kept.Assignments).Archiving(archives.Now()).InForce();
        }
        catch (InvalidDataException error)
        {
            throw new UnreadAssignmentsException(error);
        }
    }

    private static async Task<bool> DoneAsync(Task appended)
    {
        await appended.ConfigureAwait(false);
        return true;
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
