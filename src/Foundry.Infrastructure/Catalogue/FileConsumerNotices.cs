using System.Text;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The notices to the consumers of each team space in the folder the replicas share (FR-303, Q3):
/// <c>&lt;foundry.decisions.directory&gt;/&lt;team space&gt;/consumer-notices.jsonl</c>, one line per notice
/// (<see cref="ConsumerNoticeLines"/>), appended under the lock of the file (<see cref="JsonLinesJournal"/>), never
/// rewritten. Only the notices of the last <see cref="Tail"/> bytes are read. A team space reads only its own file, never
/// through a link (§11 Isolation).
/// </summary>
internal sealed class FileConsumerNotices(string directory, Action<string>? skipped = null) : IConsumerNoticesGateway
{
    /// <summary>The bytes of the end of the file read: far more than the notices a team space keeps.</summary>
    internal const long Tail = 1_048_576;

    private readonly JsonLinesJournal journal = new(directory, "consumer-notices.jsonl");
    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public Task<TeamNotices> NoticesOfAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpace);
        return journal.ReadLastAsync(teamSpace, Tail, lines => ConsumerNoticeLines.NoticesOf(teamSpace, lines, skipped), cancellationToken);
    }

    public Task AddAsync(TeamSpaceId teamSpace, ConsumerNotice notice, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpace);
        ArgumentNullException.ThrowIfNull(notice);
        return journal.AppendAsync(teamSpace, Encoding.UTF8.GetBytes(ConsumerNoticeLines.LineOf(notice)), cancellationToken);
    }
}
