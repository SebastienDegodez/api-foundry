using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The APIs of a team space that received traffic, each with its candidate examples attached to its operations, and the
/// contract sources that did not answer (E2.3), read through <see cref="TrafficCandidates"/>. The Java
/// <c>ListTrafficCandidates</c> query only carried the team space.
/// </summary>
public sealed class ListTrafficCandidatesUseCase(TrafficCandidates candidates)
{
    public TrafficCandidateList List(TeamSpaceId teamSpaceId) => candidates.Of(teamSpaceId);
}
