using Foundry.Api.Security;
using Foundry.Infrastructure.Stores;

namespace Foundry.Api.Settings;

/// <summary>
/// The database of the Settings screen (#618 AC-04, design D6), <c>GET /api/storage/connection</c>: the storage mode of the
/// instance and whether its database answers within two seconds (<see cref="StateStorageModule.DatabaseAnswersAsync"/>), <c>null</c> in file mode.
/// Asked apart from the other settings, so that a database that does not answer holds nothing back; an unavailable
/// database is a state, never a refusal, and Foundry's probes never ask it (NFR-003).
/// </summary>
internal static class StorageConnectionEndpoints
{
    public static RouteGroupBuilder MapStorageConnection(this RouteGroupBuilder api, IConfiguration configuration)
    {
        api.MapGet("/storage/connection", async (HttpContext context, CallerTeamSpace caller, CancellationToken cancellation) =>
        {
            caller.Of(context);
            var reachable = await context.RequestServices.DatabaseAnswersAsync(configuration, cancellation);
            return new StorageConnectionView(StateStorageModule.ModeOf(configuration), reachable);
        });
        return api;
    }
}
