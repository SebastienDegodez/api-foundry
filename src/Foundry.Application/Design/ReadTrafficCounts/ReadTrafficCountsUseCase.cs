using System.Diagnostics.CodeAnalysis;
namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="ReadTrafficCountsQuery"/> (FR-102, FR-103, NFR-02): the summed counts of each API the team space owns
/// or shares, an API in both sources being one, each operation of its contract with its counts, or « no traffic
/// observed » when none counted it, never an alert (E2.10). Reads the counts only, never the traffic in memory.
/// </summary>
public sealed class ReadTrafficCountsUseCase(ISummedTrafficCountsGateway summed, TrafficFlows flows)
{
    private readonly ISummedTrafficCountsGateway summed = summed;
    private readonly TrafficFlows flows = flows;

    [SuppressMessage("Performance", "CA1822", Justification = "Skeleton of DISTILL: DELIVER gives it its behaviour and its state")]
    public TrafficCountsViewModel Handle(ReadTrafficCountsQuery query) => new(null, 0, 0, []);
}
