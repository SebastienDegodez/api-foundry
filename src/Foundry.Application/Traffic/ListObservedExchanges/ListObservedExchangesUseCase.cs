using Foundry.Application.Shared;
using Foundry.Application.Traffic.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Traffic;

/// <summary>
/// Open host service of Traffic observation: the exchanges this team space received and still keeps, in arrival order
/// (E2.3, E2.7, §11 Données): those of this team space only (§11 Isolation), those its retention still keeps, as plain
/// records: no type of <c>Foundry.Domain.Traffic</c> leaves Traffic observation. The read is that of <see cref="IObservedTraffic"/>.
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class ListObservedExchangesUseCase(IObservedTraffic traffic, IUserAuthorization user)
{
    public async Task<IReadOnlyList<ObservedExchange>> ListAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(teamSpaceId);
        return await traffic.ListAsync(teamSpaceId, cancellationToken);
    }
}
