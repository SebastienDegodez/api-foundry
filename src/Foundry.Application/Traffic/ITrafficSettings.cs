using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.Application.Traffic;

/// <summary>
/// Port: what the team space sets for the traffic it receives: its body aliases (E2.2), its retention (§11 Données) and
/// whether it receives traffic at all (E2.5); the standard settings when it sets none. Answered by Team context's published
/// query.
/// </summary>
public interface ITrafficSettings
{
    /// <summary>The body attributes and the retention of the team space.</summary>
    ValueTask<TrafficSettings> SettingsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>Whether the team space receives traffic.</summary>
    ValueTask<ReceptionSwitch> ReceptionOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
