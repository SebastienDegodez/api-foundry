using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// The implementation of <see cref="ITeamSpaceTrafficSettings"/>: a team space's body aliases, retention and reception
/// switch, read again on every call from its own folder (E2.2, E2.5, §11 Données). No entry point: the downstream adapters of
/// Test design, Proposal and Traffic call it through the interface.
/// </summary>
public sealed class TeamSpaceTrafficSettings(ITeamTrafficSettingsGateway settings) : ITeamSpaceTrafficSettings
{
    public async ValueTask<PublishedTrafficSettings> SettingsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        var traffic = await settings.SettingsOfAsync(teamSpaceId, cancellationToken);
        return new PublishedTrafficSettings([.. traffic.Bodies.Request.Names], [.. traffic.Bodies.Response.Names], (int)traffic.Retention.Days);
    }

    public async ValueTask<bool> ReceivesTrafficAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        (await settings.ReceptionOfAsync(teamSpaceId, cancellationToken)).Receives();
}
