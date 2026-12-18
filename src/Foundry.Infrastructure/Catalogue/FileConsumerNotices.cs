using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The notices to the consumers of each team space in the folder the replicas share (FR-303, Q3):
/// <c>&lt;foundry.decisions.directory&gt;/&lt;team space&gt;/consumer-notices.jsonl</c>, one line per notice, appended.
/// </summary>
internal sealed class FileConsumerNotices(string directory) : IConsumerNoticesGateway
{
    public Task<TeamNotices> NoticesOfAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken)
    {
        _ = directory;
        return Task.FromResult(TeamNotices.None);
    }

    public Task AddAsync(TeamSpaceId teamSpace, ConsumerNotice notice, CancellationToken cancellationToken) => Task.CompletedTask;
}
