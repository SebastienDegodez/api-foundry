using System.Globalization;

namespace Foundry.Domain.Design;

/// <summary>
/// The escapes that stand for a set of characters, with the meaning they have in Java without flags: <c>\d \w \s</c> and
/// <c>\p{Alpha}</c> read ASCII only, <c>\h</c> and <c>\v</c> the Unicode blanks and line ends, <c>\p{L}</c> the Unicode
/// categories.
/// </summary>
internal static class ClassEscapes
{
    private static readonly CodeUnitSet Digits = CodeUnitSet.Range('0', '9');
    private static readonly CodeUnitSet Upper = CodeUnitSet.Range('A', 'Z');
    private static readonly CodeUnitSet Lower = CodeUnitSet.Range('a', 'z');
    private static readonly CodeUnitSet Letters = Upper.Union(Lower);
    private static readonly CodeUnitSet Alphanumeric = Letters.Union(Digits);
    private static readonly CodeUnitSet Words = Alphanumeric.Union(CodeUnitSet.Of("_"));
    private static readonly CodeUnitSet Spaces = CodeUnitSet.Of(" \t\n\u000B\f\r");
    private static readonly CodeUnitSet Blanks = CodeUnitSet.Of(" \t\u00A0\u1680\u180E\u202F\u205F\u3000").Union(CodeUnitSet.Range('\u2000', '\u200A'));
    private static readonly CodeUnitSet LineEnds = CodeUnitSet.Of("\n\u000B\f\r\u0085\u2028\u2029");

    /// <summary>The ASCII classes <c>\p{Name}</c> of Java's <c>Pattern</c>.</summary>
    private static readonly Dictionary<string, CodeUnitSet> Posix = new(StringComparer.Ordinal)
    {
        ["Lower"] = Lower,
        ["Upper"] = Upper,
        ["ASCII"] = CodeUnitSet.Range('\u0000', '\u007F'),
        ["Alpha"] = Letters,
        ["Digit"] = Digits,
        ["Alnum"] = Alphanumeric,
        ["Punct"] = CodeUnitSet.Of("!\"#$%&'()*+,-./:;<=>?@[\\]^_`{|}~"),
        ["Graph"] = CodeUnitSet.Range('!', '~'),
        ["Print"] = CodeUnitSet.Range(' ', '~'),
        ["Blank"] = CodeUnitSet.Of(" \t"),
        ["Cntrl"] = CodeUnitSet.Range('\u0000', '\u001F').Union(CodeUnitSet.Of("\u007F")),
        ["XDigit"] = Digits.Union(CodeUnitSet.Range('a', 'f')).Union(CodeUnitSet.Range('A', 'F')),
        ["Space"] = Spaces,
    };

    /// <summary>Abbreviations of the Unicode general categories, in the order of <see cref="UnicodeCategory"/>.</summary>
    private static readonly string[] Categories =
    [
        "Lu", "Ll", "Lt", "Lm", "Lo", "Mn", "Mc", "Me", "Nd", "Nl", "No", "Zs", "Zl", "Zp", "Cc", "Cf", "Cs", "Co",
        "Pc", "Pd", "Ps", "Pe", "Pi", "Pf", "Po", "Sm", "Sc", "Sk", "So", "Cn",
    ];

    /// <summary>The word characters, ASCII only, as a class.</summary>
    internal static string WordClass => Words.Class(false);

    /// <summary>
    /// The set an escape stands for (<c>d D w W s S h H v V p P</c>, the last two with their name read from the pattern);
    /// null for any other escape.
    /// </summary>
    internal static EscapedSet? Of(char escaped, JavaPatternReader reader) => escaped switch
    {
        'd' => new EscapedSet(Digits, false),
        'D' => new EscapedSet(Digits, true),
        'w' => new EscapedSet(Words, false),
        'W' => new EscapedSet(Words, true),
        's' => new EscapedSet(Spaces, false),
        'S' => new EscapedSet(Spaces, true),
        'h' => new EscapedSet(Blanks, false),
        'H' => new EscapedSet(Blanks, true),
        'v' => new EscapedSet(LineEnds, false),
        'V' => new EscapedSet(LineEnds, true),
        'p' => new EscapedSet(Property(reader), false),
        'P' => new EscapedSet(Property(reader), true),
        _ => null,
    };

    /// <summary>The set of <c>\p{Name}</c> or <c>\pL</c> (the name is read after the <c>p</c>); an unknown name is refused.</summary>
    private static CodeUnitSet Property(JavaPatternReader reader)
    {
        var name = reader.Skip('{') ? reader.UpTo('}') : reader.Take(1);
        return Posix.TryGetValue(name, out var posix) ? posix : Category(Unprefixed(name));
    }

    private static string Unprefixed(string name) =>
        name.StartsWith("general_category=", StringComparison.Ordinal) ? name["general_category=".Length..]
        : name.StartsWith("gc=", StringComparison.Ordinal) ? name["gc=".Length..]
        : name.StartsWith("Is", StringComparison.Ordinal) ? name[2..]
        : name;

    /// <summary>The units of a general category (<c>Lu</c>) or of a whole group of them (<c>L</c>); <c>LC</c> is the cased letters.</summary>
    private static CodeUnitSet Category(string name) =>
        name is "LC" ? Category("Lu").Union(Category("Ll")).Union(Category("Lt"))
        : Categories.Any(category => category.StartsWith(name, StringComparison.Ordinal)) && name.Length is 1 or 2
            ? CodeUnitSet.Where(unit => Abbreviation(unit).StartsWith(name, StringComparison.Ordinal))
            : throw new PatternSyntaxException();

    private static string Abbreviation(char unit) => Categories[(int)CharUnicodeInfo.GetUnicodeCategory(unit)];
}
