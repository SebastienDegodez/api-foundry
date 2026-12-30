namespace Foundry.Domain.Catalogue;

/// <summary>
/// A name of a <see cref="CatalogueIndex"/> and its words, cut once when the index is built (FR-106, Q1): the words of the
/// name, and those it is also found by (the teams of an API and what its contract says of it, the group, the messages or the types of an operation, EP-002-S03).
/// </summary>
internal sealed record IndexedName(SearchHit Hit, NameWords Words)
{
    internal static IndexedName Of(SearchHit hit, IEnumerable<string> alsoFoundBy) =>
        new(hit, new NameWords(SearchWords.Of(hit.Name()), SearchWords.Of(string.Join(' ', alsoFoundBy))));

    internal int Rank(SearchWords typed) => Hit.Rank(Words.IsNamedBy(typed));
}

/// <summary>
/// The words of a name, and the words it is also found by: a word typed finds the name when it starts one of either; the
/// name is found exactly when the words typed are its own (Q2).
/// </summary>
internal sealed record NameWords(SearchWords Own, SearchWords Also)
{
    /// <summary>Every word the name is found by.</summary>
    internal IEnumerable<string> All() => Own.Words.Concat(Also.Words);

    /// <summary>Whether each word typed starts a word of the name itself.</summary>
    internal bool IsNamedBy(SearchWords typed) => typed.Words.All(word => Own.Words.Any(own => own.StartsWith(word, StringComparison.Ordinal)));

    internal bool IsExactly(SearchWords typed) => Own.IsExactly(typed);
}
