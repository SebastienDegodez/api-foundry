using Foundry.Application.TeamSpace.Published;
using Foundry.Application.Traffic;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.Infrastructure.Traffic;

/// <summary>
/// Traffic observation's port <see cref="ITrafficSettings"/> answered by Team context's published query
/// <see cref="ITeamSpaceTrafficSettings"/> (E2.2, E2.5, §11 Données): the reads are translated into Traffic's model.
/// </summary>
internal sealed class TrafficSettingsOfTeam(ITeamSpaceTrafficSettings settings) : ITrafficSettings
{
    public async ValueTask<TrafficSettings> SettingsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        var published = await settings.SettingsOfAsync(teamSpaceId, cancellationToken);
        return new TrafficSettings(
            new BodyAttributes(new AttributeNames(published.RequestBodyAttributes), new AttributeNames(published.ResponseBodyAttributes)),
            RetentionPeriod.OfDays(published.RetentionDays));
    }

    public async ValueTask<ReceptionSwitch> ReceptionOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        await settings.ReceivesTrafficAsync(teamSpaceId, cancellationToken) ? ReceptionSwitch.On : ReceptionSwitch.Off;
}
