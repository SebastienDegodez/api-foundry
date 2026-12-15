using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// The delivered examples journal of each team space, an append-only log (FR-104, PRD §11 Audit): the examples each pull
/// request opened delivers, and how each pull request settled. It holds no value of an example (NFR-02) and outlives the
/// proposals it comes from. Additions only: a reader ignores what it does not know.
/// </summary>
public interface IDeliveredExamplesJournalGateway : IKeptDeliveredExamplesGateway
{
    /// <summary>Keeps what the pull request opened delivers.</summary>
    ValueTask RecordAsync(TeamSpaceId teamSpaceId, ExamplePullRequestOpened opened, CancellationToken cancellationToken);

    /// <summary>Keeps how the pull request settled: whether the settlement was kept.</summary>
    ValueTask<bool> SettleAsync(TeamSpaceId teamSpaceId, PullRequestSettled settled, CancellationToken cancellationToken);
}
