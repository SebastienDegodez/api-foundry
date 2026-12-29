namespace Foundry.Domain.Catalogue;

/// <summary>
/// The hidden names a text writes in words (FR-602), first-class collection: an <c>operationId</c>, a channel, a field, an example.
/// Found by the letters of what a text writes: every text of a contract is searched for every name of the company.
/// </summary>
internal sealed class HiddenWords
{
    private readonly ILookup<string, HiddenWord> words;
    private readonly int longest;

    private HiddenWords(IEnumerable<HiddenWord> words)
    {
        this.words = words.ToLookup(word => word.Letters);
        longest = this.words.Select(word => word.Key.Length).DefaultIfEmpty().Max();
    }

    /// <summary>These hidden names, each knowing the longer names among those shown that hold it; one without any letter nor digit is in no text.</summary>
    internal static HiddenWords Of(IEnumerable<string> hidden, IEnumerable<string> shown)
    {
        var read = shown.Select(NameLetters.Of).Distinct().ToList();
        return OfLetters(hidden.Select(NameLetters.Of).Where(letters => letters.Length > 0).Distinct(), read);
    }

    /// <summary>The hidden names of these letters, among the shown names of those.</summary>
    internal static HiddenWords OfLetters(IEnumerable<string> hidden, IReadOnlyCollection<string> shown) => new(hidden.Select(letters => HiddenWord.Of(letters, shown)));

    /// <summary>These and those.</summary>
    internal HiddenWords And(HiddenWords others) => new(All().Concat(others.All()));

    /// <summary>These but those a partner reads there.</summary>
    internal HiddenWords But(IEnumerable<string> shown)
    {
        var read = shown.Select(NameLetters.Of).ToHashSet();
        return new(All().Where(word => !read.Contains(word.Letters)));
    }

    internal bool ToldBy(WrittenWords written) => written.NamesUpTo(longest).SelectMany(name => words[name]).Any(word => word.ToldBy(written));

    /// <summary>The letters of each of them.</summary>
    internal IEnumerable<string> Letters => words.Select(word => word.Key);

    private IEnumerable<HiddenWord> All() => words.SelectMany(word => word);
}

/// <summary>A hidden name by its letters, and the longer shown names that hold it: <c>refunds</c> tells nothing in <c>refunds.create</c>, shown.</summary>
internal sealed record HiddenWord(string Letters, IReadOnlyList<ShownAround> Shown)
{
    internal static HiddenWord Of(string letters, IEnumerable<string> shown) =>
        new(letters, [.. shown.Where(name => name.Length > letters.Length).SelectMany(name => NameLetters.PlacesIn(name, letters).Select(offset => new ShownAround(name, offset)))]);

    internal bool ToldBy(WrittenWords written) => written.PlacesOf(Letters).Any(place => !Shown.Any(name => written.WritesAt(place - name.Offset, name.Letters)));
}

/// <summary>A shown name that holds a hidden one, and where it holds it.</summary>
internal sealed record ShownAround(string Letters, int Offset);
