using Foundry.Application.Catalogue;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The catalogue the document and the mocks of each partner company are written from (A2.9): the APIs deleted are in it, so that a restoration
/// gives them back at once, and are named apart, so that no text of another API names one and that their mocks stay as they are. What a partner reads of this document holds none of them
/// (<see cref="ShownOutsideWithoutDeleted"/>).
/// </summary>
internal sealed class CatalogueWrittenForPartners(IKeptCatalogueGateway whole, IDeletedApis deletions) : IKeptCatalogueGateway
{
    public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => whole.ReadAsync(cancellationToken);

    public Task<PrivateApis> PrivateApisAsync(CancellationToken cancellationToken) => whole.PrivateApisAsync(cancellationToken);

    public Task<IReadOnlySet<ApiName>> DeletedAsync(CancellationToken cancellationToken) => deletions.DeletedAsync(cancellationToken);
}
