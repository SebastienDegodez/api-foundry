namespace Foundry.Application.Catalogue;

/// <summary>
/// Port of <see cref="DiscoverApisUseCase"/>: the internal view of the catalogue, as the Foundry instance serves it to the
/// person, with their identity (FR-501): an API it does not serve to them is in no answer, nor in any count.
/// </summary>
public interface IDiscoverableApisGateway
{
    /// <summary>The APIs of this scope, by name, and when the catalogue was last read; <see cref="CatalogueAnswerUnreadableException"/> when the answer is no catalogue.</summary>
    Task<DiscoveredApisViewModel> ServedAsync(CatalogueScopeChoice scope, CancellationToken cancellationToken);
}
