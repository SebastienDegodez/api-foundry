using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The inverted index of the names of one view of the catalogue (FR-106, NFR-02), written by hand and kept in memory: each
/// word of each name (<see cref="SearchWords"/>) gives the names that hold it. It knows only what the projection of the
/// view keeps for everyone, the names of the APIs, of their operations and of the fields of their requests, the teams that
/// own an API, the group of an operation (EP-002-S03), its messages for an Events API, its types and its description for a GraphQL one, its messages and its description for a gRPC one, whose service is found by its own, and the skills on the published card of its agent, never a record of a team. A search finds the names in which each word typed starts a word, the APIs first, then the skills found by their name, then the operations, then
/// the fields, then the skills found by what they do or their keywords, three of one API at most; in each kind the exact names first, then in alphabetical order, regardless of case, then by operation and
/// by API; it shows <see cref="SearchAnswer.MostShown"/> at most, and counts them all (Q1, Q2).
/// </summary>
public sealed class CatalogueIndex
{
    private readonly ValueList<IndexedName> names;
    private readonly WordPostings postings;

    private CatalogueIndex(ValueList<IndexedName> names)
    {
        this.names = names;
        postings = WordPostings.Of(names.Select(name => name.Words));
    }

    /// <summary>The index of these APIs, their operations and their fields.</summary>
    public static CatalogueIndex Of(IEnumerable<SearchableApi> apis) =>
        new([.. apis.SelectMany(api => api.Names())
            .OrderBy(name => name.Hit.Name(), StringComparer.OrdinalIgnoreCase)
            .ThenBy(name => name.Hit.Name(), StringComparer.Ordinal)
            .ThenBy(name => name.Hit.OperationName(), StringComparer.Ordinal)
            .ThenBy(name => name.Hit.ApiName(), StringComparer.Ordinal)]);

    /// <summary>The names each word typed starts a word of, or a word they are also found by, in the order of the results; none when nothing was typed.</summary>
    public SearchAnswer Find(SearchWords typed) => Find(typed, null);

    /// <summary>
    /// The names found, as <see cref="Find(SearchWords)"/>, of the APIs among <paramref name="seen"/> only, the catalogue as the
    /// person sees it (A5.2): an API hidden from them is neither shown nor counted. One no team owns is found by its name alone,
    /// never by an operation, a field nor a skill (A4.2).
    /// </summary>
    public SearchAnswer Find(SearchWords typed, CatalogueEntries? seen) => typed.IsBlank() ? SearchAnswer.None : Answer(typed, seen);

    private SearchAnswer Answer(SearchWords typed, CatalogueEntries? seen)
    {
        var found = typed.Words
            .Select(postings.Starting)
            .Aggregate((kept, next) => kept.Intersect(next))
            .Select(position => names[position])
            .Where(name => seen is null || Shows(seen, name.Hit))
            .OrderBy(name => name.Rank(typed))
            .ThenBy(name => !name.Words.IsExactly(typed))
            .Select(name => name.Hit)
            .ToList();
        return new SearchAnswer([.. found.Except(SkillsBeyondTheMost(found)).Take(SearchAnswer.MostShown)], found.Count);
    }

    private static IEnumerable<SearchHit> SkillsBeyondTheMost(IEnumerable<SearchHit> found) => found
        .Where(hit => hit.Spot.Skill is not null)
        .GroupBy(hit => hit.Api)
        .SelectMany(skills => skills.Skip(SearchAnswer.MostSkillsOfAnApi));

    private static bool Shows(CatalogueEntries seen, SearchHit hit) =>
        seen.Named(hit.Api.Name) is { } entry && (hit.Spot == HitSpot.TheApi || !entry.Owner().IsCommon());
}
