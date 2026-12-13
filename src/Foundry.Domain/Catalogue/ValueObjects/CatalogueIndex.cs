using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The inverted index of the names of one view of the catalogue (FR-106, NFR-02), written by hand and kept in memory: each
/// word of each name (<see cref="SearchWords"/>) gives the names that hold it. It knows only what the projection of the
/// view keeps for everyone, the names of the APIs, of their operations and of the fields of their requests, never a record
/// of a team. A search finds the names in which each word typed starts a word, the APIs first, then the operations, then
/// the fields; in each kind the exact names first, then in alphabetical order, regardless of case, then by operation and
/// by API; it shows <see cref="SearchAnswer.MostShown"/> at most, and counts them all (Q1, Q2).
/// </summary>
public sealed class CatalogueIndex
{
    private readonly ValueList<SearchHit> hits;
    private readonly WordPostings postings;

    private CatalogueIndex(ValueList<SearchHit> hits)
    {
        this.hits = hits;
        postings = WordPostings.Of(hits.Select(hit => SearchWords.Of(hit.Name())));
    }

    /// <summary>The index of a catalogue with no API.</summary>
    public static CatalogueIndex None { get; } = new([]);

    /// <summary>The index of these APIs, their operations and their fields.</summary>
    public static CatalogueIndex Of(IEnumerable<SearchableApi> apis) =>
        new([.. apis.SelectMany(api => api.Hits())
            .OrderBy(hit => hit.Rank())
            .ThenBy(hit => hit.Name(), StringComparer.OrdinalIgnoreCase)
            .ThenBy(hit => hit.Name(), StringComparer.Ordinal)
            .ThenBy(hit => hit.OperationName(), StringComparer.Ordinal)
            .ThenBy(hit => hit.ApiName(), StringComparer.Ordinal)]);

    /// <summary>The names each word typed starts a word of, in the order of the results; none when nothing was typed.</summary>
    public SearchAnswer Find(SearchWords typed) => typed.IsBlank() ? SearchAnswer.None : Answer(typed);

    private SearchAnswer Answer(SearchWords typed)
    {
        var found = typed.Words
            .Select(postings.Starting)
            .Aggregate((kept, next) => kept.Intersect(next))
            .Select(position => hits[position])
            .OrderBy(hit => hit.Rank())
            .ThenBy(hit => !SearchWords.Of(hit.Name()).IsExactly(typed))
            .ToList();
        return new SearchAnswer([.. found.Take(SearchAnswer.MostShown)], found.Count);
    }
}
