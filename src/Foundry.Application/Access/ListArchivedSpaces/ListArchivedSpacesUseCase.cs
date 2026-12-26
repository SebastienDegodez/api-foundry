using Foundry.Application.Shared;

namespace Foundry.Application.Access;

/// <summary>Handles <see cref="ListArchivedSpacesQuery"/> (A2.2): for an administrator of the instance alone, asked before anything is read.</summary>
public sealed class ListArchivedSpacesUseCase(IKeptSpaceArchivesGateway journal, IKeptSpacesGateway spaces, IUserAuthorization authorization)
{
    public async Task<ArchivedSpacesViewModel> HandleAsync(ListArchivedSpacesQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        return ArchivedSpacesViewModel.Of(await journal.ReadAsync(cancellationToken), await spaces.ReadAsync(cancellationToken));
    }
}
