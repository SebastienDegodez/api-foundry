using Foundry.Application.Shared;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Handles <see cref="ListApiAssignmentsQuery"/> (A4.1): for an administrator of the instance alone, the APIs of the catalogue with their
/// owner, those without one first, those assigned which the catalogue holds no more, and the decisions, the most recent first. An API
/// private to a team they are not in is named nowhere; one the catalogue holds no more is private to the space it is assigned to. While the
/// repositories cannot be read, the list still is, and says of each API assigned that its partners would lose it: the withdrawal is refused then.
/// </summary>
public sealed class ListApiAssignmentsUseCase(IKeptAssignmentsGateway journal, IAssignmentSources sources, IUserAuthorization authorization)
{
    public async Task<ApiAssignmentsViewModel> HandleAsync(ListApiAssignmentsQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        var held = await journal.ReadAsync(cancellationToken);
        var teams = authorization.TeamSpaces();
        var known = await sources.ApisAsync(teams, cancellationToken);
        var hidden = known.Hidden.Union(held.Withheld(known.Gone, teams)).ToHashSet();
        var gone = new List<GoneApi>();
        foreach (var api in held.InForce().Names().Except(hidden).Except(known.Apis.Select(one => one.Api.Name)))
        {
            gone.Add(new GoneApi(api, await sources.PartnersOfAsync(api, cancellationToken)));
        }

        return ApiAssignmentsViewModel.Of(new ListedAssignments(held, known.Apis, gone, await LostAsync(known.Lost, cancellationToken)), hidden);
    }

    /// <summary>The APIs the partners would lose, their assignment withdrawn; as if no space had a repository while nobody can tell.</summary>
    private async Task<IReadOnlySet<ApiName>> LostAsync(LostOnceWithdrawn lost, CancellationToken cancellationToken)
    {
        try
        {
            return lost((await sources.RepositoryOwnersAsync(cancellationToken)).OwnerOf);
        }
        catch (TeamRepositoriesUnreadableException)
        {
            return lost(_ => ApiOwner.Common());
        }
    }
}
