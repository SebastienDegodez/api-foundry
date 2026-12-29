using Foundry.Application.Shared;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="ListSpaceRolesQuery"/> (A2.2): the roles in force of the team space and the journal of their
/// decisions, for its members, an agent of theirs only when it was given these roles, and the administrators of the instance, and whether the caller may change them.
/// </summary>
public sealed class ListSpaceRolesUseCase(IKeptRolesGateway kept, IUserAuthorization authorization)
{
    public async Task<SpaceRolesViewModel> HandleAsync(ListSpaceRolesQuery query, CancellationToken cancellationToken)
    {
        SpaceMembers.RequireReading(authorization, query.Space);
        authorization.RequireGivenToAdminister(null);
        return SpaceRolesViewModel.Of(query.Space.Value, SpaceMembers.AreManagedBy(authorization, query.Space), await kept.ReadAsync(query.Space, cancellationToken));
    }
}
