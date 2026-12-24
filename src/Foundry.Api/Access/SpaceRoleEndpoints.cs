using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Access;

/// <summary>
/// The roles of a team space in the Administration (A2.2, A2.3, principle 7), for an administrator of the instance only
/// (<c>NotAnAdministrator</c>, 403, the use cases checking it too). <c>GET /api/admin/team-spaces/{space}/roles</c>: each group
/// that has a role, and the journal of the decisions, the most recent first. <c>PUT …/roles</c>, body
/// <c>{ "group": "GRP-SEC-AUDIT", "role": "reader" }</c> (<c>reader</c>, <c>contributor</c> or <c>administrator</c>), gives a group
/// a role; <c>DELETE …/roles?group=acme/payments</c> withdraws the one it has, the name of the group outside the path
/// because it may hold a <c>/</c>. Both answer the roles as they now are; a space, a group or a role that cannot be read is
/// refused with <c>MalformedRequest</c> (400).
/// </summary>
internal static class SpaceRoleEndpoints
{
    public static RouteGroupBuilder MapSpaceRoles(this RouteGroupBuilder api)
    {
        var roles = api.MapAdministration().MapGroup("/team-spaces/{space}/roles");
        roles.MapGet("", async (string space, ListSpaceRolesUseCase list, CancellationToken cancellationToken) =>
            await list.HandleAsync(new ListSpaceRolesQuery(SpaceOf(space)), cancellationToken));
        roles.MapPut("", async (string space, SpaceRoleBody? body, HttpContext context, DecideSpaceRoleUseCase decide, ListSpaceRolesUseCase list,
            IHostApplicationLifetime lifetime) =>
        {
            await decide.HandleAsync(DecisionOf(context, space, new GroupRoleChoice(GroupOf(body?.Group), RoleOf(body))), lifetime.ApplicationStopping);
            return await list.HandleAsync(new ListSpaceRolesQuery(SpaceOf(space)), context.RequestAborted);
        });
        roles.MapDelete("", async (string space, string? group, HttpContext context, DecideSpaceRoleUseCase decide, ListSpaceRolesUseCase list,
            IHostApplicationLifetime lifetime) =>
        {
            await decide.HandleAsync(DecisionOf(context, space, new GroupRoleChoice(GroupOf(group), null)), lifetime.ApplicationStopping);
            return await list.HandleAsync(new ListSpaceRolesQuery(SpaceOf(space)), context.RequestAborted);
        });
        return api;
    }

    private static DecideSpaceRoleCommand DecisionOf(HttpContext context, string space, GroupRoleChoice choice) =>
        new(new RoleDecisionId(Guid.NewGuid()), SpaceOf(space), choice, CallerName.Of(context).Name);

    private static TeamSpaceId SpaceOf(string space) =>
        TeamSpaceId.IsTeamSpace(space) ? new TeamSpaceId(space) : throw new MalformedRequestException("space");

    private static GroupName GroupOf(string? group) => GroupName.Named(group) ?? throw new MalformedRequestException("group");

    private static SpaceRole RoleOf(SpaceRoleBody? body) => body?.Role switch
    {
        "reader" => SpaceRole.Reader,
        "contributor" => SpaceRole.Contributor,
        "administrator" => SpaceRole.Administrator,
        _ => throw new MalformedRequestException("role"),
    };
}

/// <summary>The body of a role given: the group, as the identity provider names it, and <c>reader</c>, <c>contributor</c> or <c>administrator</c>.</summary>
internal sealed record SpaceRoleBody(string? Group, string? Role);
