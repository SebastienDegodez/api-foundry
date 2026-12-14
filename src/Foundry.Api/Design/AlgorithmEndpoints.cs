using Foundry.Api.Security;
using Foundry.Application.Design;

namespace Foundry.Api.Design;

/// <summary>
/// The algorithm catalogue of the caller's team space (E1.12), <c>GET /api/algorithms</c>: zone 2 of the Context screen,
/// each algorithm with its version and whether the team keeps it on. Read only; the list is the catalogue loaded at
/// start-up, the state is the team's own configuration.
/// </summary>
internal static class AlgorithmEndpoints
{
    public static RouteGroupBuilder MapAlgorithms(this RouteGroupBuilder api)
    {
        api.MapGet("/algorithms", async (HttpContext context, CallerTeamSpace caller, ListAlgorithmsUseCase algorithms, CancellationToken cancellation) =>
            await algorithms.HandleAsync(new ListAlgorithmsQuery(caller.Of(context)), cancellation));
        return api;
    }
}
