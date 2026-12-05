using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Traffic;

/// <summary>
/// Open host service of Traffic observation: the window the traffic this team space keeps covers (E2.18, §11 Données):
/// its retention, 7 days unless its team sets another, cut to what its log has kept complete (E2.10): after a restart,
/// on its first day or once the log forgot a reception to stay within its bounds, the window is what was really
/// observed.
/// </summary>
public sealed class RetrieveObservationWindowUseCase(ITeamTrafficSettingsGateway settings, IExchangeLog log, TimeProvider clock)
{
    public ObservationWindow Retrieve(TeamSpaceId teamSpaceId) =>
        new(settings.SettingsOf(teamSpaceId).Retention.Window(clock.GetUtcNow(), log.CompleteSince(teamSpaceId)));
}
