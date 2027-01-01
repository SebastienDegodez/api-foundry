using Foundry.Api.Security;
using Foundry.Toolkit.Settings;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The page « Connecter un agent » (EP-002-S03, FR-206, FR-205, NFR-04), <c>GET /api/portal/agents</c>: the address of API
/// Foundry MCP the instance publishes (<c>foundry.mcp.address</c>, an absolute http or https address; null otherwise), the
/// accesses an agent the caller connects receives (the team context of the team space the caller works in, the
/// <c>Foundry-Team-Space</c> header or their only team space, none otherwise; and the reading of the catalogue, the scope
/// <c>api_foundry.catalogue</c> of its token), the tools the server exposes, as the plan of API Foundry
/// MCP declares them, and what else an agent reads of the portal. Nothing of it is a token nor a secret: the agent receives
/// its own token by an authorization flow, never from this page.
/// </summary>
internal static class AgentConnectionEndpoints
{
    /// <summary>The setting that publishes the public address of API Foundry MCP.</summary>
    public const string AddressSetting = "foundry.mcp.address";

    /// <summary>The permissions Foundry grants an agent: the reading of the catalogue, and the proposals a person reviews (EP-002-S06).</summary>
    private static readonly string[] Permissions = ["catalogue.read", "proposals.review"];

    /// <summary>
    /// The tools API Foundry MCP exposes, as the plan of deploy/mcp/configuration declares them: <c>search_apis</c>
    /// (EP-002-S03), <c>get_operation</c>, <c>get_changes</c>, <c>get_guide</c>, <c>get_agent_card</c>, <c>get_contract_text</c>, <c>get_contract_score</c>, <c>score_contract</c> and <c>get_team_context</c> (EP-002-S05), <c>propose_contract_change</c> (EP-002-S06), then those that administer what the person of the agent gave it (A6.8).
    /// </summary>
    private static readonly AgentToolView[] Tools =
        [new("search_apis", AgentToolView.Read), new("get_operation", AgentToolView.Read), new("get_changes", AgentToolView.Read), new("get_guide", AgentToolView.Read), new("get_agent_card", AgentToolView.Read), new("get_contract_text", AgentToolView.Read), new("get_contract_score", AgentToolView.Read), new("score_contract", AgentToolView.Read), new("get_team_context", AgentToolView.Read), new("propose_contract_change", AgentToolView.Review),
         new("get_api_visibility", AgentToolView.Read),
         new("change_api_visibility", AgentToolView.Administer),
         new("get_api_calendar", AgentToolView.Read),
         new("announce_service_end", AgentToolView.Administer),
         new("get_space_roles", AgentToolView.Read),
         new("give_space_role", AgentToolView.Administer),
         new("withdraw_space_role", AgentToolView.Administer)];

    /// <summary>What else an agent reads of the portal: the index of the catalogue (EP-002-S02) and the context of each API (EP-002-S01).</summary>
    private static readonly string[] AlsoAvailable = [AgentContextEndpoints.IndexPath.TrimStart('/'), "context.md"];

    public static RouteGroupBuilder MapAgentConnection(this RouteGroupBuilder api, IConfiguration configuration)
    {
        var address = Published(FoundrySettings.Text(configuration, AddressSetting));
        api.MapGet("/portal/agents", (HttpContext context, CallerTeamSpace caller) =>
            new AgentConnectionView(address, caller.WorkingIn(context)?.Value, Permissions, Tools, AlsoAvailable));
        return api;
    }

    private static string? Published(string? setting) =>
        Uri.TryCreate(setting, UriKind.Absolute, out var address) && (address.Scheme == Uri.UriSchemeHttps || address.Scheme == Uri.UriSchemeHttp)
            ? setting
            : null;
}

/// <summary>The page « Connecter un agent »: the address of API Foundry MCP, the accesses of an agent, its tools and what else it reads.</summary>
internal sealed record AgentConnectionView(
    string? Address,
    string? TeamContext,
    IReadOnlyList<string> Permissions,
    IReadOnlyList<AgentToolView> Tools,
    IReadOnlyList<string> AlsoAvailable);

/// <summary>A tool of API Foundry MCP and its use: <c>read</c>, <c>review</c> when a person reviews what it proposes, or <c>administer</c> when it changes what its person gave it to administer.</summary>
internal sealed record AgentToolView(string Name, string Use)
{
    public const string Read = "read";
    public const string Review = "review";
    public const string Administer = "administer";
}
