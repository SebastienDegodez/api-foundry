using Foundry.Application.Proposal;
using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// The delivered examples journals of the team spaces that are not archived (A2.2): the pull requests of a space archived are followed again
/// once it is restored. For the follow-up alone; what the journals hold stays whole for whoever reads them otherwise.
/// </summary>
internal sealed class DeliveriesOfOpenSpaces(IDeliveredExamplesJournalGateway deliveries, IArchivedSpaces archives) : IDeliveredExamplesJournalGateway
{
    public ValueTask<ExampleDeliveries> JournalAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => deliveries.JournalAsync(teamSpaceId, cancellationToken);

    public async ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken)
    {
        var archived = await archives.ReadAsync(cancellationToken);
        return [.. (await deliveries.TeamSpacesAsync(cancellationToken)).Where(space => !archived.Contain(space))];
    }

    public ValueTask RecordAsync(TeamSpaceId teamSpaceId, ExamplePullRequestOpened opened, CancellationToken cancellationToken) =>
        deliveries.RecordAsync(teamSpaceId, opened, cancellationToken);

    public ValueTask<bool> SettleAsync(TeamSpaceId teamSpaceId, PullRequestSettled settled, CancellationToken cancellationToken) =>
        deliveries.SettleAsync(teamSpaceId, settled, cancellationToken);
}
