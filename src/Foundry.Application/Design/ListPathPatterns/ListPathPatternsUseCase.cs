using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>The path patterns of a team space, built from its sources and its journal (E2.8, E2.12). Reads only.</summary>
public sealed class ListPathPatternsUseCase(IPathPatternSources sources, IPathDecisionJournalGateway journal)
{
    public async ValueTask<PathPatternListViewModel> ListAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        await PathReads.Of(sources, journal).ListedAsync(teamSpaceId, cancellationToken);
}
