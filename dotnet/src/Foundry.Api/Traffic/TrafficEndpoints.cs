using Foundry.Api.Security;
using Foundry.Application.Shared.Traffic;
using Foundry.Application.Traffic;
using Foundry.Infrastructure.Settings;

namespace Foundry.Api.Traffic;

/// <summary>
/// The traffic of the caller's team space (E2.1, E2.3, E2.7): its traffic listener and the Collector configuration that
/// reaches it (<c>GET /api/traffic</c>, zones 3 and 4 of the Sources screen) and the exchanges it keeps
/// (<c>GET /api/traffic/exchanges</c>). Translates the request into the use cases' inputs; the rules live in Traffic
/// observation.
/// </summary>
internal static class TrafficEndpoints
{
    public static RouteGroupBuilder MapTraffic(this RouteGroupBuilder api, IConfiguration configuration)
    {
        // The OTLP address a team's Collector exports to, as the Sources screen shows it: Foundry's own for this deployment.
        var endpoint = FoundrySettings.Text(configuration, "foundry.otlp.endpoint") ?? "https://foundry.example.com:4318";
        var traffic = api.MapGroup("/traffic");
        traffic.MapGet("", (HttpContext context, CallerTeamSpace caller, SummarizeTrafficReceptionUseCase summarize) =>
            TrafficView.Of(summarize.Summarize(caller.Of(context)), endpoint));
        traffic.MapGet("/exchanges", (HttpContext context, CallerTeamSpace caller, ListObservedExchangesUseCase exchanges) =>
            exchanges.List(caller.Of(context)));
        return api;
    }
}
