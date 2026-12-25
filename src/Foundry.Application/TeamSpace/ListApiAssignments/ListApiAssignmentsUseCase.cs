using Foundry.Application.Shared;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Handles <see cref="ListApiAssignmentsQuery"/> (A4.1): for an administrator of the instance alone, the APIs of the catalogue with their
/// owner, those without one first, those assigned which the catalogue holds no more, and the decisions, the most recent first. An API
/// private to a team they are not in is named nowhere.
/// </summary>
public sealed class ListApiAssignmentsUseCase(IKeptAssignmentsGateway journal, IAssignmentSources sources, IUserAuthorization authorization)
{
    public async Task<ApiAssignmentsViewModel> HandleAsync(ListApiAssignmentsQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        var held = await journal.ReadAsync(cancellationToken);
        var known = await sources.ApisAsync(authorization.TeamSpaces(), cancellationToken);
        var gone = new List<GoneApi>();
        foreach (var api in held.InForce().Names.Except(known.Hidden).Except(known.Apis.Select(one => one.Api.Name)))
        {
            gone.Add(new GoneApi(api, await sources.PartnersOfAsync(api, cancellationToken)));
        }

        return ApiAssignmentsViewModel.Of(held, known, gone);
    }
}
