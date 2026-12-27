using System.Data.Common;
using Foundry.Application.TeamSpace;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The journal of the validation by another team (A4.7), read again on every call, so that a decision holds from the next one on, whichever
/// replica serves it. One that cannot be read may have disabled it: no other team validates then
/// (<see cref="OtherTeamValidationUnreadableException"/>), the administrators still do; the operator is told once, until it is read again.
/// </summary>
internal sealed class OtherTeamValidationJournal(IOtherTeamValidationLines lines, Action<string>? tell = null) : IOtherTeamValidationJournalGateway
{
    private const string Source = "the journal of who may validate them";
    private const string Stopped = "Only the administrators of the instance validate the claims on the APIs";

    private readonly UnreadSources unread = new(tell ?? StoreFiles.Warn, Stopped);

    public Task<OtherTeamValidation> ReadAsync(CancellationToken cancellationToken) =>
        ReadableAsync(async () => HeldIn(await lines.ReadAsync(cancellationToken).ConfigureAwait(false)));

    public Task RecordAsync(OtherTeamValidationDecisionId id, Func<OtherTeamValidation, OtherTeamValidationDecision?> decide, CancellationToken cancellationToken) => ReadableAsync(async () =>
    {
        await lines.AppendAsync(id.Text, kept => decide(HeldIn(kept)) is { } decision ? OtherTeamValidationLines.LineOf(id, decision) : null, cancellationToken).ConfigureAwait(false);
        return true;
    });

    private static OtherTeamValidation HeldIn(IEnumerable<string> kept) => OtherTeamValidation.Of(kept.Select(OtherTeamValidationLines.DecisionOf));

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
            throw new OtherTeamValidationUnreadableException(error);
        }
    }
}
