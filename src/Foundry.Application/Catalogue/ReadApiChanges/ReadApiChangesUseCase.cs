using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadApiChangesQuery"/>: the comparisons of the API the last pass of the projection kept in the
/// internal view of the catalogue, the most recent first; « première version, rien à comparer », dated by its import, for
/// an API Microcks holds in one version and that no comparison names. Reading never reads Microcks nor the forge.
/// </summary>
public sealed class ReadApiChangesUseCase(ICatalogueStoreGateway store)
{
    public async Task<ApiChangesViewModel> HandleAsync(ReadApiChangesQuery query, CancellationToken cancellationToken)
    {
        var catalogue = await store.ReadAsync(cancellationToken);
        var comparisons = (catalogue?.Comparisons ?? VersionComparisons.None).Of(query.Api);
        var entries = catalogue?.Entries ?? CatalogueEntries.None;
        return new(comparisons.Select(VersionComparisonViewModel.Of))
        {
            FirstVersion = !comparisons.Any() && entries.IsFirstVersion(query.Api),
            ImportedAt = entries.Named(query.Api)?.Import.Date.At,
        };
    }
}
