using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// The delivered examples journal of each team space, an append-only log (FR-104, PRD §11 Audit): the examples each pull
/// request opened delivers, and how each pull request settled. It holds no value of an example (NFR-02) and outlives the
/// proposals it comes from. Additions only: a reader ignores what it does not know.
/// </summary>
public interface IDeliveredExamplesJournalGateway
{


    /// <summary>What the team space's journal holds.</summary>
    ExampleDeliveries Journal(TeamSpaceId teamSpaceId);

    /// <summary>The team spaces that hold a journal.</summary>
    IReadOnlyList<TeamSpaceId> TeamSpaces();

    /// <summary>The asynchronous form of <see cref="Record"/>.</summary>
    ValueTask RecordAsync(TeamSpaceId teamSpaceId, ExamplePullRequestOpened opened, CancellationToken cancellationToken);

    /// <summary>The asynchronous form of <see cref="Settle"/>: whether the settlement was kept.</summary>
    ValueTask<bool> SettleAsync(TeamSpaceId teamSpaceId, PullRequestSettled settled, CancellationToken cancellationToken);

    /// <summary>The asynchronous form of <see cref="Journal"/>.</summary>
    ValueTask<ExampleDeliveries> JournalAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The asynchronous form of <see cref="TeamSpaces"/>.</summary>
    ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken);
}
