using Foundry.Application.Shared;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Handles <see cref="ListSdkRepositoriesQuery"/> (EP-007 AC-01, AC-04): every SDK repository given to Foundry, in the order
/// they were given, for an administrator only (<see cref="IUserAuthorization.RequireAdministrator"/>): the setting of the SDK
/// repositories is offered to whoever may read them.
/// </summary>
public sealed class ListSdkRepositoriesUseCase(IUserAuthorization authorization, ISdkRepositoriesGateway repositories)
{
    public async Task<IReadOnlyList<SdkRepositoryViewModel>> HandleAsync(ListSdkRepositoriesQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        authorization.RequireAdministrator();
        return SdkRepositoryViews.Of((await repositories.ReadAsync(cancellationToken)).All);
    }
}
