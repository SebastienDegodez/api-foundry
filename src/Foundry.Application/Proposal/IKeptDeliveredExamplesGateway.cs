using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: the delivered examples journal of each team space, as it is read (FR-104, PRD §11 Audit). Reads only.
/// </summary>
public interface IKeptDeliveredExamplesGateway
{
    /// <summary>What the team space's journal holds.</summary>
    ValueTask<ExampleDeliveries> JournalAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The team spaces that hold a journal.</summary>
    ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken);
}
