using Foundry.Application.TeamSpace;

namespace Foundry.Api.TeamSpace;

/// <summary>
/// The team context an agent reads through API Foundry MCP, its tool <c>get_team_context</c> (FR-203, FR-205, NFR-02):
/// <c>GET /api/portal/agents/team-context?team=</c>. The use case reads from the user's rights the space the person
/// consented the agent for (the <c>foundry_space</c> claim of the token the Foundry API receives) and the team spaces the
/// person belongs to now. A team another than the consented one, unknown or not a team space name, answers as an absent
/// context. The agent scope <c>api_foundry.catalogue</c> is checked by API Foundry MCP on the agent's token
/// (deploy/mcp/configuration/api-foundry-mcp.json), as for <c>GET /api/portal/search</c>: the token this route receives is
/// the person's own, obtained by elicitation, which carries no agent scope.
/// </summary>
internal static class AgentTeamContextEndpoints
{
    public static RouteGroupBuilder MapAgentTeamContext(this RouteGroupBuilder api)
    {
        api.MapGet("/portal/agents/team-context", (string? team, ReadTeamContextUseCase read, CancellationToken cancellation) =>
            read.HandleAsync(new ReadTeamContextQuery(team), cancellation));
        return api;
    }
}
