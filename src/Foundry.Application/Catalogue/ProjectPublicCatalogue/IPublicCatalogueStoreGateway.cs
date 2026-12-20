namespace Foundry.Application.Catalogue;

/// <summary>Port of <c>ProjectPublicCatalogueUseCase</c>: where the « public » view of the catalogue is kept (A5.2), replaced whole by each projection.</summary>
public interface IPublicCatalogueStoreGateway
{
    /// <summary>Replaces the public view with this one.</summary>
    Task WriteAsync(PublicCatalogueView view, CancellationToken cancellationToken);
}
