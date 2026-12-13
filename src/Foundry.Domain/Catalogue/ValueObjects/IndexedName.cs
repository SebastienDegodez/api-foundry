namespace Foundry.Domain.Catalogue;

/// <summary>A name of a <see cref="CatalogueIndex"/> and its words, cut once when the index is built (FR-106, Q1).</summary>
internal sealed record IndexedName(SearchHit Hit, SearchWords Words)
{
    internal static IndexedName Of(SearchHit hit) => new(hit, SearchWords.Of(hit.Name()));
}
