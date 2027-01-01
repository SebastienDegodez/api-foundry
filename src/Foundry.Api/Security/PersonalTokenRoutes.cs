using Foundry.Api.Catalogue;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;

namespace Foundry.Api.Security;

/// <summary>
/// What each route asks of a personal token (A6.1): the routes the command line calls, those that generate examples, and those that administer a
/// team space inside the company, each with its permission. What manages tokens, may show an API to a partner company, or says where people send their secrets for the recette, is left to the person, on the web page. Closed by default: a route that is not here takes no personal token, whatever its permission and whatever the rights of
/// its person, so that a route added tomorrow opens to none. The decision itself is that of
/// <see cref="IUserAuthorization.RequireTokenPermission"/>, which leaves every other caller alone.
/// </summary>
internal static class PersonalTokenRoutes
{
    private static readonly Dictionary<string, TokenAbility> Opened = new(StringComparer.Ordinal)
    {
        ["GET /api/portal/catalogue"] = TokenAbility.Reading,
        ["GET /api/portal/client-generator"] = TokenAbility.Reading,
        ["GET /api/portal/scores"] = TokenAbility.Reading,
        ["GET /api/portal/apis/{name}/operations"] = TokenAbility.Reading,
        ["GET /api/portal/apis/{name}/operations/{operation}"] = TokenAbility.Reading,
        ["GET /api/portal/apis/{name}/changes"] = TokenAbility.Reading,
        ["GET /api/portal/apis/{name}/client-contract"] = TokenAbility.Reading,
        ["GET /api/portal/apis/{name}/recette"] = TokenAbility.Reading,
        ["GET /api/portal/apis/{name}/sdk-repositories/{language}/contract"] = TokenAbility.Reading,
        ["GET /api/portal/apis/{name}/sdk-repositories/{language}/contract/{commit}"] = TokenAbility.Reading,
        ["GET /api/proposals/{id}"] = TokenAbility.Reading,
        ["GET /api/proposals/{id}/archive"] = TokenAbility.Reading,
        ["GET /api/proposals/{id}/pull-request-description"] = TokenAbility.Reading,
        ["GET /api/proposals/{id}/preview"] = TokenAbility.Reading,
        ["GET /api/proposals/{id}/checks"] = TokenAbility.Reading,
        ["GET /api/proposals/{id}/automatic-merge"] = TokenAbility.Reading,
        ["GET /api/traffic/divergences"] = TokenAbility.Reading,
        ["GET /api/audits/correction"] = TokenAbility.Reading,
        ["POST /api/workflows/traffic"] = TokenAbility.Reading,
        ["POST /api/workflows/traffic/file"] = TokenAbility.Reading,
        ["POST /api/proposals"] = TokenAbility.Generation,
        ["POST /api/proposals/scenarios"] = TokenAbility.Generation,
        ["POST /api/proposals/repository"] = TokenAbility.Generation,
        ["POST /api/proposals/microcks"] = TokenAbility.Generation,
        ["POST /api/workflows/arazzo-examples"] = TokenAbility.Generation,
        ["POST /api/traffic/candidates"] = TokenAbility.Generation,
        ["POST /api/traffic/har"] = TokenAbility.Generation,
        ["DELETE /api/proposals/{id}"] = TokenAbility.Proposal,
        ["DELETE /api/proposals/scenarios/{id}"] = TokenAbility.Proposal,
        ["DELETE /api/proposals/repository/{id}"] = TokenAbility.Proposal,
        ["DELETE /api/proposals/microcks/{id}"] = TokenAbility.Proposal,
        ["DELETE /api/workflows/arazzo-examples/{id}"] = TokenAbility.Proposal,
        ["DELETE /api/traffic/candidates/{id}"] = TokenAbility.Proposal,
        ["POST /api/proposals/{id}/items/accept"] = TokenAbility.Proposal,
        ["POST /api/proposals/{id}/items/reject"] = TokenAbility.Proposal,
        ["POST /api/proposals/{id}/items/correct"] = TokenAbility.Proposal,
        ["POST /api/proposals/{id}/approval"] = TokenAbility.Proposal,
        ["PUT /api/proposals/{id}/pull-request-description"] = TokenAbility.Proposal,
        ["POST /api/proposals/{id}/pull-request"] = TokenAbility.Proposal,
        ["POST /api/audits/correction/pull-request"] = TokenAbility.Proposal,
        ["DELETE /api/proposals/{id}/pull-request/{pullRequest}"] = TokenAbility.Proposal,
        ["DELETE /api/audits/correction/pull-request/{pullRequest}"] = TokenAbility.Proposal,
        ["GET /api/admin/team-spaces/{space}/roles"] = TokenAbility.Administration,
        ["PUT /api/admin/team-spaces/{space}/roles"] = TokenAbility.Administration,
        ["DELETE /api/admin/team-spaces/{space}/roles"] = TokenAbility.Administration,
        ["GET /api/admin/team-spaces/{space}/api-rights"] = TokenAbility.Administration,
        ["GET /api/admin/team-spaces/{space}/api-rights/explained"] = TokenAbility.Administration,
        ["PUT /api/admin/team-spaces/{space}/api-rights"] = TokenAbility.Administration,
        ["DELETE /api/admin/team-spaces/{space}/api-rights"] = TokenAbility.Administration,
        ["GET /api/portal/apis/{name}/visibility"] = TokenAbility.Administration,
        ["GET /api/portal/apis/{name}/calendar"] = TokenAbility.Administration,
        ["POST /api/portal/apis/{name}/calendar/service-end"] = TokenAbility.Administration,
    };

    /// <summary>
    /// The routes open to an agent its person connected (A6.5): those the tools of API Foundry MCP call, those that read or propose examples, and those of the
    /// only API it manages or of the roles of its space, when it was given them until a day (A6.8). The use case tells which of the two: another API is refused there. Those of
    /// <see cref="Opened"/> that review are left to a person whatever was given.
    /// </summary>
    private static readonly Dictionary<string, TokenAbility> OpenedToAgents = new(
        Opened.Where(route => route.Value < TokenAbility.Proposal).Concat(
        [
            new("GET /api/portal/search", TokenAbility.Reading),
            new("GET /api/portal/apis/{name}/context.md", TokenAbility.Reading),
            new("GET /api/portal/apis/{name}/operations/{operation}/context.md", TokenAbility.Reading),
            new("GET /api/portal/apis/{name}/changes.md", TokenAbility.Reading),
            new("GET /api/portal/apis/{name}/guides.md", TokenAbility.Reading),
            new("GET /api/portal/apis/{name}/agent-card.json", TokenAbility.Reading),
            new("GET /api/portal/apis/{name}/contract-text", TokenAbility.Reading),
            new("GET /api/portal/agents/contract-score", TokenAbility.Reading),
            new("POST /api/portal/agents/contract-score", TokenAbility.Reading),
            new("GET /api/portal/agents/team-context", TokenAbility.Reading),
            new("POST /api/portal/agents/contract-evolutions", TokenAbility.Generation),
            new("GET /api/admin/team-spaces/{space}/roles", TokenAbility.Administration),
            new("PUT /api/admin/team-spaces/{space}/roles", TokenAbility.Administration),
            new("DELETE /api/admin/team-spaces/{space}/roles", TokenAbility.Administration),
            new("GET /api/portal/apis/{name}/visibility", TokenAbility.Administration),
            new("PUT /api/portal/apis/{name}/visibility", TokenAbility.Administration),
            new("GET /api/portal/apis/{name}/calendar", TokenAbility.Administration),
            new("POST /api/portal/apis/{name}/calendar/service-end", TokenAbility.Administration),
        ]), StringComparer.Ordinal);

    /// <summary>The routes open to an agent.</summary>
    public static IEnumerable<string> AllOfAgents => OpenedToAgents.Keys;

    /// <summary>The routes open to a personal token.</summary>
    public static IEnumerable<string> All => Opened.Keys;

    /// <summary>
    /// Asks the permission of the route before it runs. A route open to anyone needs none, unless it shows more to who is signed in: one the
    /// table names, or the index of the catalogue, which is read as the rest of the catalogue is.
    /// </summary>
    public static async Task RequireAsync(HttpContext context, RequestDelegate next)
    {
        if (context.GetEndpoint() is { } endpoint)
        {
            var needed = NeededBy(context.Request.Method, endpoint, UserAuthorizationModule.IsAgent(context.User) ? OpenedToAgents : Opened)
                ?? (IsTheIndex(endpoint) ? TokenAbility.Reading : null);
            if (needed is not null || endpoint.Metadata.GetMetadata<IAllowAnonymous>() is null)
            {
                context.RequestServices.GetRequiredService<IUserAuthorization>().RequireTokenPermission(needed);
            }
        }

        await next(context);
    }

    private static bool IsTheIndex(Endpoint endpoint) => endpoint is RouteEndpoint { RoutePattern.RawText: AgentContextEndpoints.IndexPath };

    /// <summary>The permission this route asks; none when it is open to no personal token.</summary>
    public static TokenAbility? NeededBy(string method, Endpoint endpoint) => NeededBy(method, endpoint, Opened);

    /// <summary>The permission the route of this request asks an agent; none when it is open to no agent, or asks none.</summary>
    public static TokenAbility? NeededByAgent(HttpContext context) => context.GetEndpoint() is { } endpoint ? NeededBy(context.Request.Method, endpoint, OpenedToAgents) : null;

    /// <summary>The operation of a route, as the contract of Foundry writes it.</summary>
    public static string OperationOf(string method, RouteEndpoint route) => method + " /" + route.RoutePattern.RawText?.Trim('/');

    private static TokenAbility? NeededBy(string method, Endpoint endpoint, Dictionary<string, TokenAbility> opened) =>
        endpoint is RouteEndpoint route && opened.TryGetValue(OperationOf(method, route), out var needed) ? needed : null;
}
