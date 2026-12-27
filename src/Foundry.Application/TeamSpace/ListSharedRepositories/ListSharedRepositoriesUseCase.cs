using Foundry.Application.Shared;
using Foundry.Application.TeamSpace.Published;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Handles <see cref="ListSharedRepositoriesQuery"/> (A2.2, A2.8): for an administrator of the instance alone, the repositories the space names
/// and that other spaces own too, one attached to another while it was archived included. Asked once the space is restored, it never fails it.
/// </summary>
public sealed class ListSharedRepositoriesUseCase(IKeptRepositoriesGateway journal, IUserAuthorization authorization)
{
    public async Task<SharedRepositoriesViewModel> HandleAsync(ListSharedRepositoriesQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        try
        {
            return new SharedRepositoriesViewModel([.. (await journal.ReadAsync(cancellationToken)).SharedBy(query.Space).Select(SharedRepositoryViewModel.Of)]);
        }
        catch (TeamRepositoriesUnreadableException)
        {
            return new SharedRepositoriesViewModel(null);
        }
    }
}
