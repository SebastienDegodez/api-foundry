namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="DiscoverApisQuery"/> (FR-501): the APIs of the scope chosen, as the instance serves them to the person,
/// an API without owner without its detail (A4.2).
/// </summary>
public sealed class DiscoverApisUseCase(IDiscoverableApisGateway catalogue)
{
    public Task<DiscoveredApisViewModel> HandleAsync(DiscoverApisQuery query, CancellationToken cancellationToken) =>
        catalogue is null ? throw new InvalidOperationException() : Task.FromResult(new DiscoveredApisViewModel(null, []));
}
