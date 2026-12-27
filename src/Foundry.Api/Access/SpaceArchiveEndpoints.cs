using Foundry.Api.Security;
using Foundry.Application.Access;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Access;

/// <summary>
/// The team spaces archived (A2.2, principle 7), for an administrator of the instance alone, as the use cases decide (<c>NotAnAdministrator</c>,
/// 403, whatever is asked). <c>GET /api/admin/archived-team-spaces</c>: those archived now and the journal, the most recent first.
/// <c>POST</c> of the same path, body <c>{ "space": "livraison" }</c>, archives one, refused (409) with the names of the APIs to transfer
/// first while it owns any; <c>DELETE</c>, with <c>space</c> in the query, restores it. Both answer the list as it now is, the restoration with
/// the repositories the space now shares with others.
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
        archived.MapDelete("", async (string? space, HttpContext context, [AsParameters] RestorationUseCases useCases, IHostApplicationLifetime lifetime) =>
        {
            await useCases.Restore.HandleAsync(new RestoreTeamSpaceCommand(NewId(), space, CallerName.Of(context).Name), lifetime.ApplicationStopping);
            var shared = await useCases.Shared.HandleAsync(new ListSharedRepositoriesQuery(new TeamSpaceId(space!)), context.RequestAborted);
            var (spaces, decisions) = await useCases.List.HandleAsync(new ListArchivedSpacesQuery(), context.RequestAborted);
            return new RestoredSpaceBody(spaces, decisions, shared.Repositories);
        });
        return api;
    }

    private static RoleDecisionId NewId() => new(Guid.NewGuid());
}

/// <summary>The use cases of a restoration.</summary>
internal sealed record RestorationUseCases(RestoreTeamSpaceUseCase Restore, ListSharedRepositoriesUseCase Shared, ListArchivedSpacesUseCase List);

/// <summary>The spaces archived now and the journal, with the repositories the space restored now shares; none when nobody can tell.</summary>
internal sealed record RestoredSpaceBody(IReadOnlyList<ArchivedSpaceViewModel> Spaces, IReadOnlyList<SpaceArchiveDecisionViewModel> Decisions, IReadOnlyList<SharedRepositoryViewModel>? Shared);

/// <summary>The body of a team space archived: its identifier.</summary>
internal sealed record ArchivedSpaceBody(string? Space);
