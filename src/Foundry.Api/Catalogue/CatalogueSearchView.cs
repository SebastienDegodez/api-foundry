using Foundry.Application.Catalogue;

namespace Foundry.Api.Catalogue;

/// <summary>
/// What a search of the catalogue found, as JSON (FR-106, Q2): <c>results</c>, each with its <c>kind</c> (<c>api</c>,
/// <c>operation</c> or <c>field</c>), its API (<c>api</c>, <c>version</c>, <c>owner</c>), and its <c>operation</c> and
/// <c>field</c> (<c>null</c> when it has none), 50 at most; <c>total</c>, how many it found in all. The term searched is not
/// written back: a term no name holds and a term only a team keeps answer the same bytes (NFR-02).
/// </summary>
internal sealed record CatalogueSearchView(IReadOnlyList<CatalogueSearchResultView> Results, int Total)
{
    public static CatalogueSearchView Of(CatalogueSearchViewModel found) =>
        new([.. found.Results.Select(result => new CatalogueSearchResultView(
            KindOf(result.Kind), result.Api.Name.Value, result.Api.Version.Value, CatalogueOwnerView.Of(result.Owner), result.Operation, result.Field))],
            found.Total);

    private static string KindOf(CatalogueSearchResultKind kind) => kind switch
    {
        CatalogueSearchResultKind.Operation => "operation",
        CatalogueSearchResultKind.Field => "field",
        _ => "api",
    };
}

/// <summary>A result of a search of the catalogue as JSON.</summary>
internal sealed record CatalogueSearchResultView(string Kind, string Api, string Version, CatalogueOwnerView Owner, string? Operation, string? Field);
