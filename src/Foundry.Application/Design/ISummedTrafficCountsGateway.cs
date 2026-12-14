using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: where the sum of the counts of every replica is kept for each team space (FR-102, FR-103), written by
/// <see cref="SumTrafficCountsUseCase"/> and read by <see cref="ReadTrafficCountsUseCase"/>. A team space reads only its
/// own (§11 Isolation).
/// </summary>
public interface ISummedTrafficCountsGateway : IKeptSummedTrafficCountsGateway
{
    /// <summary>Keeps this sum for the team space, in place of the last one, without blocking; read through <see cref="IKeptSummedTrafficCountsGateway"/>.</summary>
    ValueTask WriteAsync(TeamSpaceId teamSpaceId, SummedTrafficCounts counts, CancellationToken cancellationToken);
}
