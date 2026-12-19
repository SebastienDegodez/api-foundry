using System.Diagnostics.CodeAnalysis;
using System.Security.Claims;
using Foundry.Api.Security;
using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.TeamSpace;

/// <summary>
/// The team context an agent reads through API Foundry MCP, its tool <c>get_team_context</c> (FR-203, FR-205, NFR-02):
/// <c>GET /api/portal/agents/team-context?team=</c>. The space the person consented the agent for is the claim
/// <see cref="ConsentClaim"/> of the token the Foundry API receives; the team spaces the person belongs to now are those
/// of its <c>groups</c> claim, never the administrators' group. A team another than the consented one, unknown or not a
/// team space name, answers as an absent context. The agent scope <c>api_foundry.catalogue</c> is checked by API Foundry
/// MCP on the agent's token (deploy/mcp/configuration/api-foundry-mcp.json), as for <c>GET /api/portal/search</c>: the
/// token this route receives is the person's own, obtained by elicitation, which carries no agent scope.
/// </summary>
internal static class AgentTeamContextEndpoints
{
    /// <summary>The claim of the token naming the team space the person consented the agent for.</summary>
    public const string ConsentClaim = "foundry_space";

    [RequiresUnreferencedCode("Calls Microsoft.AspNetCore.Builder.EndpointRouteBuilderExtensions.MapGet(String, Delegate)")]
    [RequiresDynamicCode("Calls Microsoft.AspNetCore.Builder.EndpointRouteBuilderExtensions.MapGet(String, Delegate)")]
    public static RouteGroupBuilder MapAgentTeamContext(this RouteGroupBuilder api)
    {
        api.MapGet("/portal/agents/team-context", (string? team, HttpContext context, CallerTeamSpace caller, ReadTeamContextUseCase read, CancellationToken cancellation) =>
            read.HandleAsync(new ReadTeamContextQuery(Consented(context.User), caller.Teams(), team), cancellation));
        return api;
    }

    private static TeamSpaceId? Consented(ClaimsPrincipal caller) =>
        caller.FindFirst(ConsentClaim)?.Value is { } space && TeamSpaceId.IsTeamSpace(space) ? new TeamSpaceId(space) : null;
}
