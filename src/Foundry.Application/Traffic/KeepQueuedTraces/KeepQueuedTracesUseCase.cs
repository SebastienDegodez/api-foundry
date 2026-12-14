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
    public async ValueTask<KeptTraces?> KeepAsync(CancellationToken cancellationToken) =>
        queue.Next() is { } traces ? await KeptAsync(traces, cancellationToken) : null;

    private async ValueTask<KeptTraces> KeptAsync(QueuedTraces traces, CancellationToken cancellationToken)
    {
        var teamSettings = await settings.SettingsOfAsync(traces.TeamSpaceId, cancellationToken);
        var reception = traces.Spans.Receive(teamSettings.Bodies);
        var now = clock.GetUtcNow();
        await log.AppendAsync(traces.TeamSpaceId, new ReceivedTraffic(now, reception), cancellationToken);
        await log.ForgetBeforeAsync(traces.TeamSpaceId, teamSettings.Retention.OldestKept(now), cancellationToken);
        return new KeptTraces(traces, new ReceptionReport(
            reception.Exchanges.Count, reception.Ignored.Count, reception.Exchanges.IncompleteCount));
    }
}
