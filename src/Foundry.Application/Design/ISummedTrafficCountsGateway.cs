using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: where the sum of the counts of every replica is kept for each team space (FR-102, FR-103), written by
/// <see cref="SumTrafficCountsUseCase"/> and read by <see cref="ReadTrafficCountsUseCase"/>. A team space reads only its
/// own (§11 Isolation).
/// </summary>
public interface ISummedTrafficCountsGateway
{
    /// <summary>The last sum written for the team space; none before the first.</summary>
    SummedTrafficCounts? Read(TeamSpaceId teamSpaceId);

    void Write(TeamSpaceId teamSpaceId, SummedTrafficCounts counts);

    /// <summary>The async twin of <see cref="Read"/>: the same sum, read without blocking.</summary>
    ValueTask<SummedTrafficCounts?> ReadAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="Write"/>: the same sum, kept without blocking.</summary>
    ValueTask WriteAsync(TeamSpaceId teamSpaceId, SummedTrafficCounts counts, CancellationToken cancellationToken);
}
