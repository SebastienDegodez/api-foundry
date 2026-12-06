namespace Foundry.Domain.Design;

/// <summary>The team's dictionaries, in name order, as <c>path.naming v2</c> reads them (E2.8).</summary>
public sealed class NamingDictionaries
{
    private readonly IReadOnlyList<NamingDictionaryFile> dictionaries;

    public NamingDictionaries(IEnumerable<NamingDictionaryFile> dictionaries)
    {
        this.dictionaries = [.. dictionaries];
    }

    /// <summary>The parameter named by the first dictionary that holds one of these values.</summary>
    internal NamedSegment? NameOf(IReadOnlyList<PathSegment> values) =>
        dictionaries.Select(dictionary => dictionary.NameOf(values)).FirstOrDefault(named => named is not null);
}
