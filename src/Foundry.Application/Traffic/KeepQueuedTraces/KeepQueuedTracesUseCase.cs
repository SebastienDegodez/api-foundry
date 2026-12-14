using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Traffic;

namespace Foundry.Application.Traffic;

/// <summary>
/// Keeps the oldest export of the queue as the traffic of its team space (E2.1, E2.2, E2.7, §11 Scalabilité); the
/// receiver calls it once per export it queued. Each HTTP server span becomes an exchange, its bodies read from the
/// team's body attributes as they are (E2.2), every other span is ignored and counted (E2.7); the reception is appended
/// to that team space's log alone (§11 Isolation), and what its retention no longer keeps is forgotten (§11 Données).
/// None when the queue is empty.
/// </summary>
public sealed class KeepQueuedTracesUseCase(ITrafficQueue queue, ITeamTrafficSettingsGateway settings, IExchangeLog log, TimeProvider clock)
{
    public KeptTraces? Keep() => queue.Next() is { } traces ? Kept(traces) : null;

    private KeptTraces Kept(QueuedTraces traces)
    {
        var teamSettings = settings.SettingsOf(traces.TeamSpaceId);
        var reception = traces.Spans.Receive(teamSettings.Bodies);
        var now = clock.GetUtcNow();
        log.Append(traces.TeamSpaceId, new ReceivedTraffic(now, reception));
        log.ForgetBefore(traces.TeamSpaceId, teamSettings.Retention.OldestKept(now));
        return new KeptTraces(traces, new ReceptionReport(
            reception.Exchanges.Count, reception.Ignored.Count, reception.Exchanges.IncompleteCount));
    }
}
