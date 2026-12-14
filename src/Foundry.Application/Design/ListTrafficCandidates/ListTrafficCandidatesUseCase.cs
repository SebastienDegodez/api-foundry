using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The APIs of a team space that received traffic, each with its candidate examples attached to its operations, and the
/// contract sources that did not answer (E2.3), read through <see cref="TrafficCandidates"/>.
/// </summary>
public sealed class ListTrafficCandidatesUseCase(ITrafficDesignSources sources)
{
    public async ValueTask<TrafficCandidateList> ListAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        TrafficCandidates.Of(await TrafficReads.Of(sources).ObservedAsync(teamSpaceId, cancellationToken));
}
