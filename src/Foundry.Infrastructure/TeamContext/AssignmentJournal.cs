using System.Data.Common;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The journal of the assignments of the APIs (A4.1), read again on every call, so that a decision holds from the next request on,
/// whichever replica serves it. One that cannot be read answers nobody, since a decision could be missing from it; the operator is told
/// once, until it is read again.
/// </summary>
internal sealed class AssignmentJournal(IAssignmentLines lines, Action<string>? tell = null) : IAssignmentJournalGateway
{
    private const string Source = "the journal of the assignments of the APIs";
    private const string Stopped = "No API is changed or shown to belong to a team space,";

    private readonly UnreadSources unread = new(tell ?? StoreFiles.Warn, Stopped);

    public async Task<ApiAssignments> ReadAsync(CancellationToken cancellationToken)
    {
        try
        {
            var held = AssignmentLines.DecisionsOf(await lines.ReadAsync(cancellationToken).ConfigureAwait(false));
            unread.Forget(Source);
            return held;
        }
        catch (Exception error) when (DoesNotRead(error))
        {
            throw Unreadable(error);
        }
    }

    public async Task<ApiAssignmentDecision?> RecordAsync(
        ApiAssignmentDecisionId id, Func<ApiAssignments, CancellationToken, Task<ApiAssignmentDecision>> decide, CancellationToken cancellationToken)
    {
        ApiAssignmentDecision? recorded = null;
        var deciding = false;
        try
        {
            await lines.AppendAsync(id.Text, async (kept, token) =>
            {
                if (AssignmentLines.Keep(kept, id))
                {
                    return null;
                }

                var held = AssignmentLines.DecisionsOf(kept);
                deciding = true;
                recorded = await decide(held, token).ConfigureAwait(false);
                deciding = false;
                return AssignmentLines.LineOf(id, recorded);
            }, cancellationToken).ConfigureAwait(false);
            return recorded;
        }
        // What the decision itself reads and cannot is no failure of this journal, and is told as it is.
        catch (Exception error) when (!deciding && DoesNotRead(error))
        {
            throw Unreadable(error);
        }
    }

    private static bool DoesNotRead(Exception error) => error is IOException or UnauthorizedAccessException or InvalidDataException or DbException;

    private ApiAssignmentsUnreadableException Unreadable(Exception error)
    {
        unread.Tell(Source, error.Message);
        return new ApiAssignmentsUnreadableException(error);
    }
}
