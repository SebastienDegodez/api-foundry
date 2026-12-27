namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="DiscoverApisQuery"/> (FR-501): the APIs of the scope chosen, as the instance serves them to the person,
/// an API without owner without its detail (A4.2).
/// </summary>
public sealed class DiscoverApisUseCase(IDiscoverableApisGateway catalogue)
{
    public async Task<DiscoveredApisViewModel> HandleAsync(DiscoverApisQuery query, CancellationToken cancellationToken)
    {
        var served = await catalogue.ServedAsync(query.Scope, cancellationToken);
        return served with { Apis = [.. served.Apis.Select(api => api.Facts.ShowsItsDetail() ? api : api with { Divergences = null, Score = null })] };
    }
}
