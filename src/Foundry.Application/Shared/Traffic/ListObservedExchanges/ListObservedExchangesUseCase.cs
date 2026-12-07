using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.Application.Shared.Traffic;

/// <summary>
/// Open host service of Traffic observation: the exchanges this team space received and still keeps, in arrival order
/// (E2.3, E2.7, §11 Données): those of this team space only (§11 Isolation), those its retention still keeps, as plain
/// records: no type of <c>Foundry.Domain.Traffic</c> leaves Traffic observation.
/// </summary>
public sealed class ListObservedExchangesUseCase(IExchangeLog log, ITeamTrafficSettingsGateway settings, TimeProvider clock)
{
    public IReadOnlyList<ObservedExchange> List(TeamSpaceId teamSpaceId) =>
        [.. log.History(teamSpaceId)
            .KeptSince(settings.SettingsOf(teamSpaceId).Retention.OldestKept(clock.GetUtcNow()))
            .Exchanges().All.Select(Observed)];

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
