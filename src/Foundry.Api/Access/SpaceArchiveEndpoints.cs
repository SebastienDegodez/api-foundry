using Foundry.Api.Security;
using Foundry.Application.Access;
using Foundry.Domain.Access;

namespace Foundry.Api.Access;

/// <summary>
/// The team spaces archived (A2.2, principle 7), for an administrator of the instance alone, as the use cases decide (<c>NotAnAdministrator</c>,
/// 403, whatever is asked). <c>GET /api/admin/archived-team-spaces</c>: those archived now and the journal, the most recent first.
/// <c>POST</c> of the same path, body <c>{ "space": "livraison" }</c>, archives one, refused (409) with the names of the APIs to transfer
/// first while it owns any; <c>DELETE</c>, with <c>space</c> in the query, restores it. Both answer the list as it now is.
/// </summary>
internal static class SpaceArchiveEndpoints
{
    public static RouteGroupBuilder MapSpaceArchives(this RouteGroupBuilder api)
    {
        var archived = api.MapGroup("/admin/archived-team-spaces");
        archived.MapGet("", async (ListArchivedSpacesUseCase list, CancellationToken cancellationToken) => await list.HandleAsync(new ListArchivedSpacesQuery(), cancellationToken));
        archived.MapPost("", async (ArchivedSpaceBody? body, HttpContext context, ArchiveTeamSpaceUseCase archive, ListArchivedSpacesUseCase list, IHostApplicationLifetime lifetime) =>
        {
            await archive.HandleAsync(new ArchiveTeamSpaceCommand(NewId(), body?.Space, CallerName.Of(context).Name), lifetime.ApplicationStopping);
            return await list.HandleAsync(new ListArchivedSpacesQuery(), context.RequestAborted);
        });
        archived.MapDelete("", async (string? space, HttpContext context, RestoreTeamSpaceUseCase restore, ListArchivedSpacesUseCase list, IHostApplicationLifetime lifetime) =>
        {
            await restore.HandleAsync(new RestoreTeamSpaceCommand(NewId(), space, CallerName.Of(context).Name), lifetime.ApplicationStopping);
            return await list.HandleAsync(new ListArchivedSpacesQuery(), context.RequestAborted);
        });
        return api;
    }

    private static RoleDecisionId NewId() => new(Guid.NewGuid());
}

/// <summary>The body of a team space archived: its identifier.</summary>
internal sealed record ArchivedSpaceBody(string? Space);
