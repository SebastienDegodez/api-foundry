using System.Data.Common;
using Foundry.Application.Catalogue;
using Foundry.Application.Catalogue.Published;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The journal of the deletions of the APIs (A2.9), read again on every call, so that a decision holds from the next request on, whichever
/// replica serves it; and the one answer to « is this API deleted » (<see cref="IDeletedApis"/>). A journal that cannot be read answers
/// nobody, since a deletion could be missing from it; the operator is told once, until it is read again.
/// </summary>
internal sealed class ApiDeletionJournal(IApiDeletionLines lines, Action<string>? tell = null) : IApiDeletionJournalGateway, IDeletedApis
{
    private const string Source = "the journal of the deletions of the APIs";
    private const string Stopped = "No API is shown, deleted or restored";

    private readonly UnreadSources unread = new(tell ?? StoreFiles.Warn, Stopped);

    public async Task<IReadOnlySet<ApiName>> DeletedAsync(CancellationToken cancellationToken) => (await ReadAsync(cancellationToken).ConfigureAwait(false)).Names();

    public async Task<ApiDeletions> ReadAsync(CancellationToken cancellationToken)
    {
        try
        {
            var held = ApiDeletionLines.DecisionsOf(await lines.ReadAsync(cancellationToken).ConfigureAwait(false));
            unread.Forget(Source);
            return held;
        }
        catch (Exception error) when (DoesNotRead(error))
        {
            throw Unreadable(error);
        }
    }

    public async Task RecordAsync(ApiDeletionDecisionId id, Func<ApiDeletions, CancellationToken, Task<ApiDeletionDecision>> decide, CancellationToken cancellationToken)
    {
        var deciding = false;
        try
        {
            await lines.AppendAsync(id.Text, async (kept, token) =>
            {
                if (ApiDeletionLines.Keep(kept, id))
                {
                    return null;
                }

                var held = ApiDeletionLines.DecisionsOf(kept);
                deciding = true;
                var decided = await decide(held, token).ConfigureAwait(false);
                deciding = false;
                return ApiDeletionLines.LineOf(id, decided);
            }, cancellationToken).ConfigureAwait(false);
        }
        // What the decision itself reads and cannot is no failure of this journal, and is told as it is.
        catch (Exception error) when (!deciding && DoesNotRead(error))
        {
            throw Unreadable(error);
        }
    }

    private static bool DoesNotRead(Exception error) => error is IOException or UnauthorizedAccessException or InvalidDataException or DbException;

    private DeletedApisUnreadableException Unreadable(Exception error)
    {
        unread.Tell(Source, error.Message);
        return new DeletedApisUnreadableException(error);
    }
}
