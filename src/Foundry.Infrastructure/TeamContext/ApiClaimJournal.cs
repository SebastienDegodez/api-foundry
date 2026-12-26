using System.Data.Common;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The journal of the claims on the APIs (A4.4), read again on every call with those of the assignments and of the repositories, so that an
/// API that receives an owner closes its claims from the next reading on, whichever replica gave it. One that cannot be read answers nobody
/// (<see cref="ApiClaimsUnreadableException"/>); the operator is told once, until it is read again.
/// </summary>
internal sealed class ApiClaimJournal(IApiClaimLines lines, IKeptRepositoriesGateway repositories, Action<string>? tell = null) : IApiClaimJournalGateway
{
    private const string Source = "the journal of the claims on the APIs, or what tells the owners of these,";
    private const string Stopped = "No API is claimed and no claim is answered";

    private readonly UnreadSources unread = new(tell ?? StoreFiles.Warn, Stopped);

    public Task<ApiClaims> ReadAsync(CancellationToken cancellationToken) => ReadableAsync(async () =>
        await ClaimsOfAsync(await lines.ReadAsync(cancellationToken).ConfigureAwait(false), cancellationToken).ConfigureAwait(false));

    public Task RecordAsync(Func<ApiClaims, CancellationToken, Task<ApiClaimEntry>> decide, CancellationToken cancellationToken) => ReadableAsync(async () =>
    {
        await lines.AppendAsync(async (kept, token) =>
            ApiClaimLines.LineOf(await decide(await ClaimsOfAsync(kept, token).ConfigureAwait(false), token).ConfigureAwait(false)), cancellationToken).ConfigureAwait(false);
        return true;
    });

    public Task ValidateAsync(ApiAssignmentDecisionId id, Func<ApiClaims, CancellationToken, Task<ApiClaimAnswer>> decide, CancellationToken cancellationToken) => ReadableAsync(async () =>
    {
        await lines.AssignAsync(id.Text, async (kept, token) =>
        {
            var (claim, decision) = await decide(await ClaimsOfAsync(kept, token).ConfigureAwait(false), token).ConfigureAwait(false);
            return AssignmentLines.LineOf(id, decision, claim);
        }, cancellationToken).ConfigureAwait(false);
        return true;
    });

    private async Task<ApiClaims> ClaimsOfAsync(KeptClaimLines kept, CancellationToken cancellationToken) => ApiClaims.Of(
        new RecordedClaims([.. kept.Claims.Select(ApiClaimLines.EntryOf)], [.. AssignmentLines.AnswersOf(kept.Assignments)]),
        new OwnershipJournals(AssignmentLines.DecisionsOf(kept.Assignments), await repositories.ReadAsync(cancellationToken).ConfigureAwait(false)));

    private async Task<T> ReadableAsync<T>(Func<Task<T>> read)
    {
        try
        {
            var answer = await read().ConfigureAwait(false);
            unread.Forget(Source);
            return answer;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException or DbException or TeamRepositoriesUnreadableException)
        {
            unread.Tell(Source, error.Message);
            throw new ApiClaimsUnreadableException(error);
        }
    }
}
