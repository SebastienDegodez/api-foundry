using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The names a text written by a team may hold and the partner who would read it may not (FR-607, NFR-07), accents ignored.
/// One this partner reads anyway tells nothing. When Foundry cannot tell them, every text may hold one.
/// </summary>
public sealed class InternalNames
{
    private readonly HiddenWords? words;

    private InternalNames(HiddenWords? words)
    {
        this.words = words;
    }

    /// <summary>Those of a source that cannot be read: no text is known to hold none.</summary>
    public static InternalNames Unreadable { get; } = new(null);

    /// <summary>These names, beside those the partner reads.</summary>
    public static InternalNames Of(IEnumerable<string> names, IEnumerable<string> shown) => OfLetters(LettersOf(names), shown);

    /// <summary>The names of these letters (<see cref="LettersOf"/>), beside those the partner reads.</summary>
    internal static InternalNames OfLetters(IEnumerable<string> letters, IEnumerable<string> shown)
    {
        List<string> read = [.. LettersOf(shown)];
        return new(HiddenWords.OfLetters(letters.Except(read), read));
    }

    /// <summary>The letters a text is searched for, accents ignored, each once; a name without any letter nor digit is in no text.</summary>
    internal static IEnumerable<string> LettersOf(IEnumerable<string> names) =>
        names.Select(name => NameLetters.Of(Unaccented.Of(name))).Where(letters => letters.Length > 0).Distinct();

    /// <summary>The letters of each of them; none when they cannot be told.</summary>
    internal IEnumerable<string>? Letters => words?.Letters;

    /// <summary>How a text may name this repository: whole, or by its last segment.</summary>
    public static IEnumerable<string> NamesOf(RepositoryName repository) => [repository.Value, repository.Value[(repository.Value.LastIndexOf('/') + 1)..]];

    /// <summary>Whether this text writes one of them.</summary>
    public bool ToldBy(string text) => words is null || words.ToldBy(WrittenText.Of(Unaccented.Of(text)).Words);
}
