using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The APIs of a team space that received traffic, each with its candidate examples attached to its operations, and the
/// contract sources that did not answer (E2.3), read through <see cref="TrafficCandidates"/>,
/// the GraphQL ones after the REST ones (<see cref="GraphQlTraffic"/>).
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class ListTrafficCandidatesUseCase(ITrafficDesignSources sources, IGraphQlTrafficSources graphQl, IUserAuthorization user)
{
    public async ValueTask<TrafficCandidateList> ListAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(teamSpaceId);
        return await TrafficReads.Of(sources).CandidatesAsync(teamSpaceId, graphQl.Asked, GraphQlTrafficReads.Of(graphQl), cancellationToken);
    }
}
