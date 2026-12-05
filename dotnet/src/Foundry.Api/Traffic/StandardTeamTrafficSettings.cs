using Foundry.Application.Shared.Traffic;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.Api.Traffic;

/// <summary>
/// Every team space with the standard traffic settings, its reception on: what Java's <c>FileSystemTeamFolder</c> answers
/// for a team whose <c>.foundry/config.yaml</c> sets nothing. A stand-in of the composition root until the team context
/// (M4) ports that adapter, which then replaces it.
/// </summary>
internal sealed class StandardTeamTrafficSettings : ITeamTrafficSettings
{
    public TrafficSettings SettingsOf(TeamSpaceId teamSpaceId) => TrafficSettings.Standard();

    public ReceptionSwitch ReceptionOf(TeamSpaceId teamSpaceId) => ReceptionSwitch.On;
}
