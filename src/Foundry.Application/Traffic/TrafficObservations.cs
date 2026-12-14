using Foundry.Application.Shared.TeamContext;
using Foundry.Application.Traffic.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.Application.Traffic;

/// <summary>
/// The implementation of <see cref="IObservedTraffic"/>: the exchanges a team space received and still keeps, in arrival
/// order, and the window they cover (E2.3, E2.7, E2.10, E2.18, §11 Données, FR-102, FR-103). Those of this team space only
/// (§11 Isolation), within its retention, as plain records: no type of <c>Foundry.Domain.Traffic</c> leaves it. No entry
/// point: the use cases and the downstream adapters of Test design and Traffic observation call it through the interface.
/// </summary>
public sealed class TrafficObservations(IExchangeLog log, ITeamTrafficSettingsGateway settings, TimeProvider clock) : IObservedTraffic
{
    public IReadOnlyList<ObservedExchange> List(TeamSpaceId teamSpaceId) =>
        [.. ReceivedAfter(teamSpaceId, null).Select(received => received.Exchange)];

    public IReadOnlyList<ReceivedExchange> ReceivedAfter(TeamSpaceId teamSpaceId, DateTimeOffset? lastCounted) =>
        log.History(teamSpaceId)
            .KeptSince(OldestKept(teamSpaceId))
            .ReceivedAfter(lastCounted)
            .ExchangesReceived((receivedAt, exchange) => new ReceivedExchange(receivedAt, Observed(exchange)));

    public DateTimeOffset OldestKept(TeamSpaceId teamSpaceId) => settings.SettingsOf(teamSpaceId).Retention.OldestKept(clock.GetUtcNow());

    public IReadOnlySet<TeamSpaceId> TeamSpaces() => log.TeamSpaces();

    /// <summary>The window: its retention, 7 days unless its team sets another, cut to what its log has kept complete (E2.10).</summary>
    public ObservationWindow Window(TeamSpaceId teamSpaceId) =>
        new(settings.SettingsOf(teamSpaceId).Retention.Window(clock.GetUtcNow(), log.CompleteSince(teamSpaceId)));

    private static ObservedExchange Observed(Exchange exchange)
    {
        var line = exchange.Request.Line;
        var request = exchange.Request.Message;
        var response = exchange.Response.Message;
        return new ObservedExchange(
            line.Method.Value, line.Target.Path, line.Target.Query, exchange.Response.Status.Value,
            request.Headers.Values, request.Body?.Content, response.Headers.Values, response.Body?.Content,
            exchange.Flow.Service?.Value, exchange.Flow.Host?.Value, exchange.Trace?.Value, exchange.Recorded)
        {
            Caller = exchange.Caller?.Value,
        };
    }
}
