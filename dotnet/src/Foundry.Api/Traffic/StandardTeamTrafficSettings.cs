using Foundry.Application.Shared.Traffic;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.Api.Traffic;

/// <summary>
/// Every team space with the standard traffic settings, its reception on: what Java's <c>FileSystemTeamFolder</c> answers
/// for a team whose <c>.foundry/config.yaml</c> sets nothing. A stand-in of the composition root until the team context
/// (M4) ports that adapter, which then replaces it. Until then a team's own settings (body aliases, retention, reception
/// switched off) are ignored: when a team-spaces directory is configured (<c>foundry.team-spaces.directory</c>), the host
/// says so at startup with a warning (a release blocker, see <c>docs/migration/inventory.md</c>).
/// </summary>
internal sealed partial class StandardTeamTrafficSettings : ITeamTrafficSettingsGateway
{
    public const string TeamSpacesDirectory = "foundry.team-spaces.directory";

    public StandardTeamTrafficSettings(string? teamSpacesDirectory, ILogger<StandardTeamTrafficSettings> logger)
    {
        if (!string.IsNullOrWhiteSpace(teamSpacesDirectory))
        {
            LogTeamSettingsIgnored(logger, teamSpacesDirectory);
        }
    }

    public TrafficSettings SettingsOf(TeamSpaceId teamSpaceId) => TrafficSettings.Standard();

    public ReceptionSwitch ReceptionOf(TeamSpaceId teamSpaceId) => ReceptionSwitch.On;

    [LoggerMessage(Level = LogLevel.Warning, Message = "The traffic settings of the teams' .foundry/config.yaml in {Directory} are ignored until the team context is ported: every team space receives, with the standard body attributes and retention")]
    private static partial void LogTeamSettingsIgnored(ILogger logger, string directory);
}
