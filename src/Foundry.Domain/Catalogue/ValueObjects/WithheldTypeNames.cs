using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The names no type of the client of a partner may cite (FR-604, FR-602, FR-607): those of the company, those of the fields and of
/// the operations masked, and those of the schemas only a masked part uses. One the partner reads anyway, alone or as a word of
/// what is served to it, in the singular or in the plural, tells nothing. Stricter than a text is judged: the name of a type is
/// written in one word, without the accents of what it cites, in the singular or in the plural, and at times in a single case.
/// </summary>
public sealed class WithheldTypeNames
{
    /// <summary>The least letters of a name looked for inside a word: a shorter one is inside too many of them, « port » in « report ».</summary>
    private const int LettersInsideAWord = 5;

    private readonly IReadOnlyList<CitedName>? cited;
    private readonly IReadOnlyList<WrittenWords> read;

    private WithheldTypeNames(IReadOnlyList<CitedName>? cited, IReadOnlyList<WrittenWords> read)
    {
        this.cited = cited;
        this.read = read;
    }

    /// <summary>Nothing is kept from the partner.</summary>
    public static WithheldTypeNames None { get; } = new([], []);

    /// <summary>What is masked and the names of the company, beside what the partner reads; every name when those of the company cannot be read.</summary>
    public static WithheldTypeNames Of(MaskedNames masked, InternalNames internals, IEnumerable<string> read) =>
        new(internals.Letters is { } letters ? CitedNames(masked.Letters.Concat(letters)) : null, WordsOf(read));

    /// <summary>These and those of the schemas only a masked part uses, beside what the partner reads there too.</summary>
    public WithheldTypeNames And(IEnumerable<string> maskedSchemas, IEnumerable<string> alsoRead) =>
        new(cited is null ? null : [.. cited, .. CitedNames(maskedSchemas)], [.. read, .. WordsOf(alsoRead)]);

    /// <summary>Whether a type of this name cites one of them.</summary>
    public bool ToldBy(string type)
    {
        var written = WordsOf([type])[0];
        var inside = IsOfOneCase(type) ? NameLetters.Of(Unaccented.Of(type)) : string.Empty;
        return cited is null || cited.Any(name => (name.IsWrittenIn(written) || name.IsInside(inside, LettersInsideAWord)) && !read.Any(name.IsWrittenIn));
    }

    /// <summary>Whether nothing tells the words of this name apart: <c>LEDGERENTRY</c>, <c>ledgerentry</c>.</summary>
    private static bool IsOfOneCase(string type) => !type.Any(char.IsUpper) || !type.Any(char.IsLower);

    private static IReadOnlyList<CitedName> CitedNames(IEnumerable<string> names) => [.. InternalNames.LettersOf(names).Select(CitedName.Of)];

    private static IReadOnlyList<WrittenWords> WordsOf(IEnumerable<string> names) => [.. names.Distinct().Select(name => WrittenWords.Of(Unaccented.Of(name)))];
}

/// <summary>A name by its letters, in the singular and in the plural: <c>categories</c> for <c>category</c>, <c>ledger</c> for <c>ledgers</c>.</summary>
internal sealed record CitedName(IReadOnlyList<string> Forms)
{
    /// <summary>The longest name whose « s » is read as its own: « gas », « news ».</summary>
    private const int LongestSingularInS = 4;

    /// <summary>The ends of a plural that added « es »: « batches », « taxes », « addresses », « statuses ». That of « caches » is read both ways.</summary>
    private static readonly string[] PluralsInEs = ["ches", "shes", "xes", "sses", "uses", "zes"];

    internal static CitedName Of(string letters) => new([letters, .. SingularsOf(letters), .. PluralsOf(letters)]);

    /// <summary>Whether these words write it whole; the words take the « s » of the plural themselves.</summary>
    internal bool IsWrittenIn(WrittenWords words) => Forms.Any(form => words.PlacesOf(form).Any());

    /// <summary>Whether these letters hold it anywhere, when it has this many letters at least.</summary>
    internal bool IsInside(string letters, int least) => Forms.Any(form => form.Length >= least && letters.Contains(form, StringComparison.Ordinal));

    private static IEnumerable<string> SingularsOf(string letters)
    {
        if (letters.Length <= LongestSingularInS || !letters.EndsWith('s') || letters.EndsWith("ss", StringComparison.Ordinal))
        {
            return [];
        }

        if (letters.EndsWith("ies", StringComparison.Ordinal))
        {
            return [letters[..^3] + "y", letters[..^1]];
        }

        return PluralsInEs.Any(end => letters.EndsWith(end, StringComparison.Ordinal)) ? [letters[..^2], letters[..^1]] : [letters[..^1]];
    }

    private static IEnumerable<string> PluralsOf(string letters) => letters.EndsWith('y') ? [letters[..^1] + "ies"] : [letters + "es"];
}
