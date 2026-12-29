using Foundry.Api.Shared;
using Foundry.Application.Access;

namespace Foundry.Api.Access;

/// <summary>A page of what an agent did, as JSON (A6.11).</summary>
internal sealed record AgentHistoryPageView(IReadOnlyList<AgentCallViewModel> Calls, PageView Page)
{
    /// <summary>The rows this page asks; past the largest number none is.</summary>
    public static AgentHistoryRows RowsOf(Paging paging) => new((int)Math.Min((long)(paging.Number - 1) * paging.Size, int.MaxValue), paging.Size);

    public static AgentHistoryPageView Of(AgentHistoryViewModel history, Paging paging) => new(history.Calls, new PageView(paging.Number, paging.Size, history.Total));
}
