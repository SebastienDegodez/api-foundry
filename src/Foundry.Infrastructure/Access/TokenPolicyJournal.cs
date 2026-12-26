using System.Data.Common;
using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The journal of what the instance allows its personal tokens (A6.2), read again on every call, so that a decision holds from the next one on,
/// whichever replica serves it. One that cannot be read may have closed them: no token is accepted (<see cref="PersonalTokensUnreadableException"/>);
/// the operator is told once, until it is read again.
/// </summary>
internal sealed class TokenPolicyJournal(ITokenPolicyLines lines, Action<string>? tell = null) : ITokenPolicyJournalGateway
{
    private const string Source = "the journal of what the instance allows them";
    private const string Stopped = "Personal tokens are refused";

    private readonly UnreadSources unread = new(tell ?? StoreFiles.Warn, Stopped);

    public Task<TokenPolicies> ReadAsync(CancellationToken cancellationToken) =>
        ReadableAsync(async () => PoliciesOf(await lines.ReadAsync(cancellationToken).ConfigureAwait(false)));

    public Task RecordAsync(RoleDecisionId id, Func<TokenPolicies, TokenPolicyDecision?> decide, CancellationToken cancellationToken) => ReadableAsync(async () =>
    {
        await lines.AppendAsync(id.Text, kept => decide(PoliciesOf(kept)) is { } decision ? TokenPolicyLines.LineOf(id, decision) : null, cancellationToken).ConfigureAwait(false);
        return true;
    });

    private static TokenPolicies PoliciesOf(IEnumerable<string> kept) => TokenPolicies.Of(kept.Select(TokenPolicyLines.DecisionOf));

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
            throw new PersonalTokensUnreadableException(error);
        }
    }
}
