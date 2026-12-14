using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Port: what the team's <c>.foundry/config.yaml</c> sets for its traffic: its body aliases (E2.2), its retention (§11
/// Données) and whether it receives traffic at all (E2.5); the standard settings when it sets none.
/// </summary>
public interface ITeamTrafficSettingsGateway
{
    TrafficSettings SettingsOf(TeamSpaceId teamSpaceId);

    /// <summary>Whether the team space receives traffic: on unless its team switched it off.</summary>
    ReceptionSwitch ReceptionOf(TeamSpaceId teamSpaceId);

    /// <summary>The async twin of <see cref="SettingsOf"/>.</summary>
    ValueTask<TrafficSettings> SettingsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="ReceptionOf"/>.</summary>
    ValueTask<ReceptionSwitch> ReceptionOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
