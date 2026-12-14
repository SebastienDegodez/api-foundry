using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>Port: the sum of the counts of every replica kept for each team space, as the team space reads it (FR-102, FR-103, §11 Isolation).</summary>
public interface IKeptSummedTrafficCountsGateway
{
    /// <summary>The last sum written for the team space; none before the first.</summary>
    ValueTask<SummedTrafficCounts?> ReadAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
