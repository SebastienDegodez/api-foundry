using Foundry.Api.Security;
using Foundry.Api.Shared;
using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Access;

/// <summary>
/// The rights given on single APIs of a team space in the Administration (A2.2, principle 7), read by the members
/// of the space, changed by its administrators and those of the instance: the use cases decide (<c>NotATeamSpaceMember</c>, <c>MembersManagementMissing</c>, 403). <c>GET /api/admin/team-spaces/{space}/api-rights</c>:
/// the APIs of the space, the rights in force and the journal of the decisions, the most recent first. <c>PUT …/api-rights</c>, body
/// <c>{ "kind": "person", "name": "karim@acme.example", "api": "acme-payments", "right": "manage" }</c>, gives one;
/// <c>DELETE …/api-rights?kind=person&amp;name=karim@acme.example&amp;api=acme-payments</c> withdraws it. Both answer the rights as they
/// now are. <c>GET …/api-rights/explained?api=acme-payments</c>: why each group and each person has a right on the API. What cannot be
/// read is refused with <c>MalformedRequest</c> (400), an API the space does not own with <c>ApiNotOwnedBySpace</c> (404).
/// </summary>
internal static class ApiRightEndpoints
{
    public static RouteGroupBuilder MapApiRights(this RouteGroupBuilder api)
    {
        var rights = api.MapGroup("/admin/team-spaces/{space}/api-rights").OfASpaceKnown();
        rights.MapGet("", async (string space, ListApiRightsUseCase list, CancellationToken cancellationToken) =>
            await list.HandleAsync(new ListApiRightsQuery(AccessRequests.SpaceOf(space)), cancellationToken));
        rights.MapGet("/explained", async (string space, string? api, Paging paging, ExplainApiRightsUseCase explain, CancellationToken cancellationToken) =>
            paging.Of(await explain.HandleAsync(new ExplainApiRightsQuery(AccessRequests.SpaceOf(space), ApiOf(api)), cancellationToken), answer => answer.Rights, (answer, rows) => answer with { Rights = rows }));
        rights.MapPut("", async (string space, ApiRightBody? body, HttpContext context, DecideApiRightUseCase decide, ListApiRightsUseCase list,
            IHostApplicationLifetime lifetime) =>
        {
            var choice = new ApiRightChoice(new HeldApi(AccessRequests.HolderOf(body?.Kind, body?.Name), ApiOf(body?.Api)), RightOf(body));
            await decide.HandleAsync(DecisionOf(context, space, choice), lifetime.ApplicationStopping);
            return await list.HandleAsync(new ListApiRightsQuery(AccessRequests.SpaceOf(space)), context.RequestAborted);
        });
        rights.MapDelete("", async (string space, string? kind, string? name, string? api, HttpContext context, DecideApiRightUseCase decide, ListApiRightsUseCase list,
            IHostApplicationLifetime lifetime) =>
        {
            var choice = new ApiRightChoice(new HeldApi(AccessRequests.HolderOf(kind, name), ApiOf(api)), null);
            await decide.HandleAsync(DecisionOf(context, space, choice), lifetime.ApplicationStopping);
            return await list.HandleAsync(new ListApiRightsQuery(AccessRequests.SpaceOf(space)), context.RequestAborted);
        });
        return api;
    }

    private static DecideApiRightCommand DecisionOf(HttpContext context, string space, ApiRightChoice choice) =>
        new(new RoleDecisionId(Guid.NewGuid()), AccessRequests.SpaceOf(space), choice, CallerName.Of(context).Name);

    private static ApiName ApiOf(string? api) => string.IsNullOrWhiteSpace(api) ? throw new MalformedRequestException("api") : new ApiName(api);

    /// <summary>« API: Modify » or « API: Manage »: « API: Read » is what every role of the team space gives already.</summary>
    private static ApiRight RightOf(ApiRightBody? body) => body?.Right switch
    {
        "modify" => ApiRight.Modify,
        "manage" => ApiRight.Manage,
        _ => throw new MalformedRequestException("right"),
    };
}

/// <summary>The body of a right given on an API: <c>group</c> and its name at the identity provider, or <c>person</c> and their address; the API and the right.</summary>
internal sealed record ApiRightBody(string? Kind, string? Name, string? Api, string? Right);
