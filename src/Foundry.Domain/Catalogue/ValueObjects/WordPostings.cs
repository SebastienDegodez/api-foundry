using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The words of the names of a <see cref="CatalogueIndex"/> in ordinal order, each with the positions of the names that
/// hold it: the words a word typed starts are found by a binary search, then read in order while they start with it.
/// </summary>
internal sealed class WordPostings
{
    private readonly string[] words;
    private readonly ValueList<int>[] positions;

    private WordPostings(IEnumerable<IGrouping<string, int>> postings)
    {
        var sorted = postings.OrderBy(posting => posting.Key, StringComparer.Ordinal).ToList();
        words = [.. sorted.Select(posting => posting.Key)];
        positions = [.. sorted.Select(posting => (ValueList<int>)[.. posting.Distinct()])];
    }

    /// <summary>The postings of the words of these names, the position of each name its rank in the sequence.</summary>
    internal static WordPostings Of(IEnumerable<SearchWords> names) =>
        new(names.SelectMany((name, position) => name.Words.Select(word => (word, position)))
            .GroupBy(posting => posting.word, posting => posting.position, StringComparer.Ordinal));

    /// <summary>The positions, in order, of the names one word of which starts with this word.</summary>
    internal IEnumerable<int> Starting(string typed)
    {
        var at = Array.BinarySearch(words, typed, StringComparer.Ordinal);
        var first = at < 0 ? ~at : at;
        return words.Skip(first)
            .TakeWhile(word => word.StartsWith(typed, StringComparison.Ordinal))
            .SelectMany((_, offset) => positions[first + offset])
            .Distinct()
            .Order();
    }
}
