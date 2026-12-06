using Foundry.Api.Security;
using Foundry.Infrastructure.Design;

namespace Foundry.Api.Settings;

/// <summary>
/// Zone 6 of the Settings screen (PRD §19, NFR-003), <c>GET /api/microcks/connection</c>: the Microcks Foundry reads, the
/// instance's one (<c>foundry.microcks.url</c>) whatever the team space, with its read-only service account and whether
/// it answers within <c>foundry.microcks.timeout</c> (<see cref="MicrocksProbe"/>). A team folder never redirects it (§11
/// Isolation). Asked apart from the other settings, so that a Microcks that does not answer holds nothing back; an
/// unreachable Microcks is a state, never a refusal.
/// </summary>
internal static class MicrocksConnectionEndpoints
{
    public static RouteGroupBuilder MapMicrocksConnection(this RouteGroupBuilder api, IConfiguration configuration)
    {
        var probe = new MicrocksProbe(
            TestDesignServices.MicrocksUrlOf(configuration), TestDesignServices.MicrocksClientIdOf(configuration), TestDesignServices.MicrocksTimeoutOf(configuration));
        api.MapGet("/microcks/connection", (HttpContext context, CallerTeamSpace caller, CancellationToken cancellation) =>
        {
            caller.Of(context);
            return probe.ConnectionAsync(cancellation);
        });
        return api;
    }
}
