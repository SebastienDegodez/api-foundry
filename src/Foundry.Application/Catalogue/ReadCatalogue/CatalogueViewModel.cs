namespace Foundry.Application.Catalogue;

/// <summary>Read model: every API of the catalogue, one per name.</summary>
public sealed record CatalogueViewModel
{
    public CatalogueViewModel(IEnumerable<CatalogueApiViewModel> apis)
    {
        Apis = [.. apis];
    }

    public IReadOnlyList<CatalogueApiViewModel> Apis { get; }
}
