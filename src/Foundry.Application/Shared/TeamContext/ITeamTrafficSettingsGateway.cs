using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Port: what the team's <c>.foundry/config.yaml</c> sets for its traffic: its body aliases (E2.2), its retention (§11
/// Données) and whether it receives traffic at all (E2.5); the standard settings when it sets none.
/// </summary>
public interface ITeamTrafficSettingsGateway
{
    /// <summary>The settings, read in place; the synchronous Traffic members of the observed traffic still call it.</summary>
    TrafficSettings SettingsOf(TeamSpaceId teamSpaceId);

    /// <summary>The settings, read without blocking.</summary>
    ValueTask<TrafficSettings> SettingsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>Whether the team space receives traffic, read without blocking.</summary>
    ValueTask<ReceptionSwitch> ReceptionOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
