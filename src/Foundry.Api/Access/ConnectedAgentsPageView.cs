using Foundry.Api.Shared;
using Foundry.Application.Access;

namespace Foundry.Api.Access;

/// <summary>A page of the agents connected, as JSON (A6.10).</summary>
internal sealed record ConnectedAgentsPageView(IReadOnlyList<ConnectedAgentViewModel> Agents, PageView Page)
{
    public static ConnectedAgentsPageView Of(ConnectedAgentsViewModel connected, Paging paging)
    {
        var (rows, page) = paging.Cut(connected.Agents);
        return new(rows, page);
    }
}
