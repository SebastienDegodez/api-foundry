using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.Application.Shared.Traffic;

/// <summary>
/// Open host service of Traffic observation: the exchanges this team space received and still keeps, in arrival order
/// (E2.3, E2.7, §11 Données): those of this team space only (§11 Isolation), those its retention still keeps, as plain
/// records: no type of <c>Foundry.Domain.Traffic</c> leaves Traffic observation. A count reads them from a position, those
/// received after the last reception it counted, each with its reception time, so that it counts each exchange once
/// (FR-102, FR-103).
/// </summary>
public sealed class ListObservedExchangesUseCase(IExchangeLog log, ITeamTrafficSettingsGateway settings, TimeProvider clock)
{
    public IReadOnlyList<ObservedExchange> List(TeamSpaceId teamSpaceId) =>
        [.. ReceivedAfter(teamSpaceId, null).Select(received => received.Exchange)];

    /// <summary>
    /// The exchanges the team space keeps that it received after that moment, every one without a moment, in arrival
    /// order, each with its reception.
    /// </summary>
    public IReadOnlyList<ReceivedExchange> ReceivedAfter(TeamSpaceId teamSpaceId, DateTimeOffset? counted) =>
        [.. log.History(teamSpaceId)
            .KeptSince(OldestKept(teamSpaceId))
            .ReceivedAfter(counted)
            .Receptions()
            .SelectMany(received => received.Reception.Exchanges.All.Select(exchange => new ReceivedExchange(received.ReceivedAt, Observed(exchange))))];

    /// <summary>The oldest reception the team space's retention still keeps (§11 Données).</summary>
    public DateTimeOffset OldestKept(TeamSpaceId teamSpaceId) => settings.SettingsOf(teamSpaceId).Retention.OldestKept(clock.GetUtcNow());

    /// <summary>The team spaces that keep traffic.</summary>
    public IReadOnlySet<TeamSpaceId> TeamSpaces() => log.TeamSpaces();

    private static ObservedExchange Observed(Exchange exchange)
    {
        var line = exchange.Request.Line;
        var request = exchange.Request.Message;
        var response = exchange.Response.Message;
        return new ObservedExchange(
            line.Method.Value, line.Target.Path, line.Target.Query, exchange.Response.Status.Value,
            request.Headers.Values, request.Body?.Content, response.Headers.Values, response.Body?.Content,
            exchange.Flow.Service?.Value, exchange.Flow.Host?.Value, exchange.Trace?.Value, exchange.Recorded);
    }
}
