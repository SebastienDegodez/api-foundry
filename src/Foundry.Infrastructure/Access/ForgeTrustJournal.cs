using System.Data.Common;
using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The journal of the trusted forges (EP-007), read again on every call, so that an organisation withdrawn is trusted no more from the next one
/// on, whichever replica serves it. One that cannot be read trusts nobody (<see cref="TrustedForgesUnreadableException"/>); the operator is
/// told once, until it is read again.
/// </summary>
internal sealed class ForgeTrustJournal(IForgeTrustLines lines, Action<string>? tell = null) : IForgeTrustJournalGateway
{
    private const string Source = "the journal of the trusted forges";
    private const string Stopped = "No organisation of Azure DevOps is trusted, declared nor withdrawn";

    private readonly UnreadSources unread = new(tell ?? StoreFiles.Warn, Stopped);

    public Task<TrustedForges> ReadAsync(CancellationToken cancellationToken) =>
        ReadableAsync(async () => ForgesOf(await lines.ReadAsync(cancellationToken).ConfigureAwait(false)));

    public Task RecordAsync(RoleDecisionId id, Func<TrustedForges, ForgeTrustDecision> decide, CancellationToken cancellationToken) => ReadableAsync(async () =>
    {
        await lines.AppendAsync(id.Text, kept => ForgeTrustLines.LineOf(id, decide(ForgesOf(kept))), cancellationToken).ConfigureAwait(false);
        return true;
    });

    private static TrustedForges ForgesOf(IEnumerable<string> kept) => TrustedForges.Of(kept.Select(ForgeTrustLines.DecisionOf));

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
            throw new TrustedForgesUnreadableException(error);
        }
    }
}
