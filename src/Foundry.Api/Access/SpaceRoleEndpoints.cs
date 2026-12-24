using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Access;

/// <summary>
/// The roles of a team space in the Administration (A2.2, A2.3, principle 7), for an administrator of the instance only
/// (<c>NotAnAdministrator</c>, 403, the use cases checking it too). <c>GET /api/admin/team-spaces</c>: the team spaces to choose among. <c>GET /api/admin/team-spaces/{space}/roles</c>: each group
/// and each person that has a role, and the journal of the decisions, the most recent first. <c>PUT …/roles</c>, body
/// <c>{ "kind": "group", "name": "GRP-SEC-AUDIT", "role": "reader" }</c> (<c>reader</c>, <c>contributor</c> or <c>administrator</c>),
/// gives a group a role, or a person named by their address with the kind <c>person</c>; <c>DELETE …/roles?kind=group&amp;name=acme/payments</c>
/// withdraws the one they have, the name outside the path because it may hold a <c>/</c>. Both answer the roles as they now are; a space, a kind, a name or a role that cannot be read is
/// refused with <c>MalformedRequest</c> (400). <c>GET /api/my-team-spaces</c>, for anyone: the team spaces where the caller has a
/// role, and whether they may change each.
/// </summary>
internal static class SpaceRoleEndpoints
{
    public static RouteGroupBuilder MapSpaceRoles(this RouteGroupBuilder api)
    {
        api.MapGet("/my-team-spaces", (ListMyTeamSpacesUseCase list) => list.Handle());
        var spaces = api.MapAdministration().MapGroup("/team-spaces");
        spaces.MapGet("", async (ListTeamSpacesUseCase list, CancellationToken cancellationToken) => await list.HandleAsync(cancellationToken));
        var roles = spaces.MapGroup("/{space}/roles");
        roles.MapGet("", async (string space, ListSpaceRolesUseCase list, CancellationToken cancellationToken) =>
            await list.HandleAsync(new ListSpaceRolesQuery(SpaceOf(space)), cancellationToken));
        roles.MapPut("", async (string space, SpaceRoleBody? body, HttpContext context, DecideSpaceRoleUseCase decide, ListSpaceRolesUseCase list,
            IHostApplicationLifetime lifetime) =>
        {
            await decide.HandleAsync(DecisionOf(context, space, new RoleChoice(HolderOf(body?.Kind, body?.Name), RoleOf(body))), lifetime.ApplicationStopping);
            return await list.HandleAsync(new ListSpaceRolesQuery(SpaceOf(space)), context.RequestAborted);
        });
        roles.MapDelete("", async (string space, string? kind, string? name, HttpContext context, DecideSpaceRoleUseCase decide, ListSpaceRolesUseCase list,
            IHostApplicationLifetime lifetime) =>
        {
            await decide.HandleAsync(DecisionOf(context, space, new RoleChoice(HolderOf(kind, name), null)), lifetime.ApplicationStopping);
            return await list.HandleAsync(new ListSpaceRolesQuery(SpaceOf(space)), context.RequestAborted);
        });
        return api;
    }

    private static DecideSpaceRoleCommand DecisionOf(HttpContext context, string space, RoleChoice choice) =>
        new(new RoleDecisionId(Guid.NewGuid()), SpaceOf(space), choice, CallerName.Of(context).Name);

    private static TeamSpaceId SpaceOf(string space) =>
        TeamSpaceId.IsTeamSpace(space) ? new TeamSpaceId(space) : throw new MalformedRequestException("space");

    private static RoleHolder HolderOf(string? kind, string? name) => kind switch
    {
        "group" => GroupName.Named(name) ?? throw new MalformedRequestException("name"),
        "person" => PersonEmail.Named(name) ?? throw new MalformedRequestException("name"),
        _ => throw new MalformedRequestException("kind"),
    };

    private static SpaceRole RoleOf(SpaceRoleBody? body) => body?.Role switch
    {
        "reader" => SpaceRole.Reader,
        "contributor" => SpaceRole.Contributor,
        "administrator" => SpaceRole.Administrator,
        _ => throw new MalformedRequestException("role"),
    };
}

/// <summary>The body of a role given: <c>group</c> and its name at the identity provider, or <c>person</c> and their address; and <c>reader</c>, <c>contributor</c> or <c>administrator</c>.</summary>
internal sealed record SpaceRoleBody(string? Kind, string? Name, string? Role);
