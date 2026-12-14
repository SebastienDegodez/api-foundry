using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.TrafficReception;

/// <summary>A path decisions journal no person wrote in: the traffic candidates as observed.</summary>
internal sealed class NoPathDecisions : IPathDecisionJournalGateway
{

    public ValueTask RecordAsync(TeamSpaceId teamSpaceId, PathPatternDecided decided, CancellationToken cancellationToken) =>
        throw new NotSupportedException("the traffic reception scenarios take no path decision");

    public ValueTask<IReadOnlyList<PathPatternDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Decisions(teamSpaceId));
    private void Record(TeamSpaceId teamSpaceId, PathPatternDecided decided) =>
        throw new NotSupportedException("the traffic reception scenarios take no path decision");

    public IReadOnlyList<PathPatternDecided> Decisions(TeamSpaceId teamSpaceId) => [];
}
