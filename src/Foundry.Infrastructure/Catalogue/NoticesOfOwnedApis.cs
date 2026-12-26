using Foundry.Application.Catalogue;
using Foundry.Application.Catalogue.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The notices kept for a team space (FR-303), but those about an API no team owns now: they name its operations, which nobody reads
/// until a team owns it (A4.2). They stay in <paramref name="notices"/>, the store the pass writes, and are read again then.
/// </summary>
internal sealed class NoticesOfOwnedApis(IKeptConsumerNoticesGateway notices, IUnownedApis unowned) : IKeptConsumerNoticesGateway
{
    public async Task<TeamNotices> NoticesOfAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken)
    {
        var without = await unowned.UnownedAsync(cancellationToken).ConfigureAwait(false);
        return TeamNotices.Of((await notices.NoticesOfAsync(teamSpace, cancellationToken).ConfigureAwait(false)).Where(notice => !without.Contains(notice.Heading.Version.Proposal.Api)));
    }
}
