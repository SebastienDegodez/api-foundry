using Foundry.Domain.Proposal;

namespace Foundry.Infrastructure.Forges;

/// <summary>
/// The rewrite of a pull request a forge holds open (FR-302, Q2): the files of a delivery pushed as one more commit on its
/// branch, and the pull request open from that branch given the title and the body of the delivery. Its address; none when
/// no pull request is open from that branch. Refused as the opening of a pull request is (<see cref="Application.Proposal.ForgeUnavailableException"/>,
/// a missing permission).
/// </summary>
internal interface IForgePullRequestUpdates
{
    ValueTask<Uri?> UpdateAsync(PullRequestDelivery delivery, CancellationToken cancellationToken);
}
