using Foundry.Application.Shared;

namespace Foundry.Application.Access;

/// <summary>
/// Handles <see cref="ListSpaceRolesQuery"/> (A2.2): the roles in force of the team space and the journal of their
/// decisions, for an administrator of the instance alone.
/// </summary>
public sealed class ListSpaceRolesUseCase(IKeptRolesGateway kept, IUserAuthorization authorization)
{
    public async Task<SpaceRolesViewModel> HandleAsync(ListSpaceRolesQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        authorization.RequireAdministrator();
        return SpaceRolesViewModel.Of(query.Space.Value, await kept.ReadAsync(query.Space, cancellationToken));
    }
}
