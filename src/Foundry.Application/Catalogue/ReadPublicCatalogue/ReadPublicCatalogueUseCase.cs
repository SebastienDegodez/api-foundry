namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadPublicCatalogueQuery"/> (A5.2): the « public » view the last projection wrote, empty before the
/// first one. No right is read: anyone, signed in or not, reads the same view.
/// </summary>
public sealed class ReadPublicCatalogueUseCase(IKeptPublicCatalogueGateway store)
{
    public async Task<PublicCatalogueView> HandleAsync(ReadPublicCatalogueQuery query, CancellationToken cancellationToken) =>
        await store.ReadAsync(cancellationToken) ?? PublicCatalogueView.Empty;
}
