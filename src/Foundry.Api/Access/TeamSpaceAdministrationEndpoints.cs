using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Access;
using Foundry.Domain.Access;

namespace Foundry.Api.Access;

/// <summary>
/// The team spaces of the instance (A2.2, principle 7). <c>GET /api/admin/team-spaces</c>: those to choose among, with their names;
/// for an administrator of the instance, every one and the journal, the most recent first. <c>POST /api/admin/team-spaces</c>,
/// body <c>{ "space": "paiements", "name": "Équipe Paiements" }</c>, creates one; <c>PUT /api/admin/team-spaces/{space}</c>, body
/// <c>{ "name": "Paiements Europe" }</c>, renames it: for an administrator of the instance alone, as the use cases decide
/// (<c>NotAnAdministrator</c>, 403, whatever the space), both answered with the spaces as they now are. <c>GET /api/my-team-spaces</c>, for anyone: the
/// team spaces where the caller has a role, their names, and whether they may change each.
/// </summary>
internal static class TeamSpaceAdministrationEndpoints
{
    public static RouteGroupBuilder MapTeamSpaces(this RouteGroupBuilder api)
    {
        api.MapGet("/my-team-spaces", async (Paging paging, ListMyTeamSpacesUseCase list, CancellationToken cancellationToken) =>
            paging.Of(await list.HandleAsync(cancellationToken), answer => answer.Spaces, (answer, rows) => answer with { Spaces = rows }));
        var spaces = api.MapGroup("/admin/team-spaces");
        spaces.MapGet("", async (ListTeamSpacesUseCase list, CancellationToken cancellationToken) => await list.HandleAsync(cancellationToken));
        spaces.MapPost("", async (TeamSpaceBody? body, HttpContext context, CreateTeamSpaceUseCase create, ListTeamSpacesUseCase list, IHostApplicationLifetime lifetime) =>
        {
            await create.HandleAsync(new CreateTeamSpaceCommand(new RoleDecisionId(Guid.NewGuid()), new TypedSpace(body?.Space, body?.Name), CallerName.Of(context).Name),
                lifetime.ApplicationStopping);
            return await list.HandleAsync(context.RequestAborted);
        });
        spaces.MapPut("/{space}", async (string space, TeamSpaceNameBody? body, HttpContext context, RenameTeamSpaceUseCase rename, ListTeamSpacesUseCase list,
            IHostApplicationLifetime lifetime) =>
        {
            await rename.HandleAsync(new RenameTeamSpaceCommand(new RoleDecisionId(Guid.NewGuid()), new TypedSpace(space, body?.Name), CallerName.Of(context).Name),
                lifetime.ApplicationStopping);
            return await list.HandleAsync(context.RequestAborted);
        });
        return api;
    }
}

/// <summary>The body of a team space created: its identifier and the name it is shown under.</summary>
internal sealed record TeamSpaceBody(string? Space, string? Name);

/// <summary>The body of a team space renamed: the name it is shown under from now on.</summary>
internal sealed record TeamSpaceNameBody(string? Name);
