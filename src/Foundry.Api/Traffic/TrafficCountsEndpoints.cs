using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Design;

namespace Foundry.Api.Traffic;

/// <summary>
/// The traffic counts of the caller's team space (FR-102, FR-103, NFR-02; <c>GET /api/traffic/counts</c>): the counts the
/// replicas kept and the projector summed, names and numbers only. Translates the request into the use case's input; the
/// rules live in Test design.
/// </summary>
internal static class TrafficCountsEndpoints
{
    public static RouteGroupBuilder MapTrafficCounts(this RouteGroupBuilder api)
    {
        api.MapGet("/traffic/counts", async (Paging paging, HttpContext context, CallerTeamSpace caller, ReadTrafficCountsUseCase read, CancellationToken cancellation) =>
            paging.Of(await read.HandleAsync(new ReadTrafficCountsQuery(caller.Of(context)), cancellation), answer => answer.Apis, (answer, rows) => answer with { Apis = [.. rows] }));
        return api;
    }
}
