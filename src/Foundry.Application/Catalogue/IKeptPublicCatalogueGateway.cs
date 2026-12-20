namespace Foundry.Application.Catalogue;

/// <summary>Port: the « public » view of the catalogue the last projection wrote (A5.2), as anyone reads it, without signing in.</summary>
public interface IKeptPublicCatalogueGateway
{
    /// <summary>The public view of the last projection; none before the first one.</summary>
    Task<PublicCatalogueView?> ReadAsync(CancellationToken cancellationToken);
}
