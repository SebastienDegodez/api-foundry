using System.Diagnostics.CodeAnalysis;
using Foundry.Application.Shared.Traffic;
using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="SumTrafficCountsCommand"/> (FR-102, FR-103): sums, for each team space, the counts of every replica
/// still within the team's retention, dated by the clock of the pass, and writes that sum.
/// </summary>
public sealed class SumTrafficCountsUseCase(
    IReplicaTrafficCountsRepository counts,
    ITeamTrafficSettingsGateway settings,
    ISummedTrafficCountsGateway summed,
    TimeProvider clock)
{
    private readonly IReplicaTrafficCountsRepository counts = counts;
    private readonly ITeamTrafficSettingsGateway settings = settings;
    private readonly ISummedTrafficCountsGateway summed = summed;
    private readonly TimeProvider clock = clock;

    [SuppressMessage("Performance", "CA1822", Justification = "Skeleton of DISTILL: DELIVER gives it its behaviour and its state")]
    public void Handle(SumTrafficCountsCommand command)
    {
    }
}
