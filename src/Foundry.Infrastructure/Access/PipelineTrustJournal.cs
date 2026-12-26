using System.Data.Common;
using Foundry.Application.Access;
using Foundry.Application.Access.Published;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The journal of the trusted pipelines (EP-007), read again on every call, so that a pipeline revoked reads nothing from the next one on, whichever
/// replica serves it. One that cannot be read trusts nobody (<see cref="TrustedPipelinesUnreadableException"/>); the operator is told once, until it is
/// read again.
/// </summary>
internal sealed class PipelineTrustJournal(IPipelineTrustLines lines, Action<string>? tell = null) : IPipelineTrustJournalGateway
{
    private const string Source = "the journal of the trusted pipelines";
    private const string Stopped = "No pipeline reads a contract, and none is authorised nor revoked";

    private readonly UnreadSources unread = new(tell ?? StoreFiles.Warn, Stopped);

    public Task<TrustedPipelines> ReadAsync(CancellationToken cancellationToken) =>
        ReadableAsync(async () => PipelinesOf(await lines.ReadAsync(cancellationToken).ConfigureAwait(false)));

    public Task RecordAsync(RoleDecisionId id, Func<TrustedPipelines, PipelineDecision> decide, CancellationToken cancellationToken) => ReadableAsync(async () =>
    {
        await lines.AppendAsync(id.Text, kept => PipelineTrustLines.LineOf(id, decide(PipelinesOf(kept))), cancellationToken).ConfigureAwait(false);
        return true;
    });

    private static TrustedPipelines PipelinesOf(IEnumerable<string> kept) => TrustedPipelines.Of(kept.Select(PipelineTrustLines.DecisionOf));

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
            throw new TrustedPipelinesUnreadableException(error);
        }
    }
}
