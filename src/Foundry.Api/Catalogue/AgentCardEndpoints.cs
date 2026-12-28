using Foundry.Application.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The card of the agent that serves an API (PRD of the portal, §12), signed in, no team space asked, as the last pass of the catalogue
/// published it: <c>GET /api/portal/apis/{name}/agent-card</c>. An API the user does not see is an unknown one (404), one no team owns is
/// refused (403), and one without agent has no card (200, <c>card</c> <c>null</c>): nothing is missing there.
/// </summary>
internal static class AgentCardEndpoints
{
    public static RouteGroupBuilder MapAgentCards(this RouteGroupBuilder api)
    {
        api.MapGet("/portal/apis/{name}/agent-card", async (string name, ReadAgentCardUseCase read, CancellationToken cancellationToken) =>
            ApiAgentCardView.Of(await read.HandleAsync(new ReadAgentCardQuery(new ApiName(name)), cancellationToken)));
        return api;
    }
}
