using System.Collections.Concurrent;
using System.Globalization;

namespace Foundry.Domain.SharedKernel;

/// <summary>
/// The escapes that stand for a set of characters, with the meaning they have in Java without flags: <c>\d \w \s</c> and
/// <c>\p{Alpha}</c> read ASCII only, <c>\h</c> and <c>\v</c> the Unicode blanks and line ends, <c>\p{L}</c> the Unicode
/// categories. The properties Java names with a prefix are read as far as the units allow: <c>\p{IsAlphabetic}</c> (letters
/// and letter numbers, without <c>Other_Alphabetic</c>), <c>\p{IsUppercase}</c> and <c>\p{IsLowercase}</c> (<c>Lu</c> and
/// <c>Ll</c>, without <c>Other_Uppercase</c> and <c>Other_Lowercase</c>), <c>\p{javaLowerCase}</c> and its kin
/// (<c>char.IsLower</c>...), <c>\p{IsLatin}</c> (the BMP letters of the Latin script) and the block <c>\p{InBasicLatin}</c>;
/// supplementary code points are never members. Any other script or block is refused.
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
    private static readonly string[] ScriptKeys = ["script=", "sc="];
    private static readonly string[] BlockKeys = ["block=", "blk="];
    private static readonly string[] CategoryPrefixes = ["general_category=", "gc=", "Is"];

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

    /// <summary>The Unicode <c>White_Space</c> property (<c>\p{IsWhite_Space}</c>).</summary>
    private static readonly CodeUnitSet WhiteSpace = CodeUnitSet.Range('\t', '\r').Union(CodeUnitSet.Of(" \u0085\u00A0\u1680\u2028\u2029\u202F\u205F\u3000"))
        .Union(CodeUnitSet.Range('\u2000', '\u200A'));

    /// <summary>The BMP code units of the Latin script, as the JDK 21 lists them.</summary>
    private static readonly (char First, char Last)[] LatinRanges =
    [
        ('A', 'Z'), ('a', 'z'), ('\u00AA', '\u00AA'), ('\u00BA', '\u00BA'), ('\u00C0', '\u00D6'), ('\u00D8', '\u00F6'),
        ('\u00F8', '\u02B8'), ('\u02E0', '\u02E4'), ('\u1D00', '\u1D25'), ('\u1D2C', '\u1D5C'), ('\u1D62', '\u1D65'),
        ('\u1D6B', '\u1D77'), ('\u1D79', '\u1DBE'), ('\u1E00', '\u1EFF'), ('\u2071', '\u2071'), ('\u207F', '\u207F'),
        ('\u2090', '\u209C'), ('\u212A', '\u212B'), ('\u2132', '\u2132'), ('\u214E', '\u214E'), ('\u2160', '\u2188'),
        ('\u2C60', '\u2C7F'), ('\uA722', '\uA787'), ('\uA78B', '\uA7CA'), ('\uA7D0', '\uA7D1'), ('\uA7D3', '\uA7D3'),
        ('\uA7D5', '\uA7D9'), ('\uA7F2', '\uA7FF'), ('\uAB30', '\uAB5A'), ('\uAB5C', '\uAB64'), ('\uAB66', '\uAB69'),
        ('\uFB00', '\uFB06'), ('\uFF21', '\uFF3A'), ('\uFF41', '\uFF5A'),
    ];

    private static readonly CodeUnitSet Latin = LatinRanges.Aggregate(CodeUnitSet.Empty, (set, range) => set.Union(CodeUnitSet.Range(range.First, range.Last)));

    /// <summary>The general categories computed once, by name.</summary>
    private static readonly ConcurrentDictionary<string, CodeUnitSet> Computed = new(StringComparer.Ordinal);

    /// <summary>Abbreviations of the Unicode general categories, in the order of <see cref="UnicodeCategory"/>.</summary>
    private static readonly string[] Categories =
    [
        "Lu", "Ll", "Lt", "Lm", "Lo", "Mn", "Mc", "Me", "Nd", "Nl", "No", "Zs", "Zl", "Zp", "Cc", "Cf", "Cs", "Co",
        "Pc", "Pd", "Ps", "Pe", "Pi", "Pf", "Po", "Sm", "Sc", "Sk", "So", "Cn",
    ];

    /// <summary>The word characters, ASCII only, as a class (written once).</summary>
    internal static readonly string WordClass = Words.Class(false);

    /// <summary>
    /// The set an escape stands for (<c>d D w W s S h H v V p P</c>, the last two with their name read from the pattern);
    /// null for any other escape. <paramref name="folded"/> is whether case is ignored (<c>(?i)</c>): a property then holds both
    /// cases of the ASCII letters it holds, and <c>Lu</c>, <c>Ll</c>, <c>Lt</c> are all the cased letters, as in Java.
    /// </summary>
    internal static EscapedSet? Of(char escaped, JavaPatternReader reader, bool folded) => escaped switch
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
        'p' => new EscapedSet(Property(reader, folded), false),
        'P' => new EscapedSet(Property(reader, folded), true),
        _ => null,
    };

    /// <summary>The set of <c>\p{Name}</c> or <c>\pL</c> (the name is read after the <c>p</c>); an unknown name is refused.</summary>
    private static CodeUnitSet Property(JavaPatternReader reader, bool folded)
    {
        var name = reader.Skip('{') ? reader.UpTo('}') : reader.Take(1);
        var members = Posix.TryGetValue(name, out var posix) ? posix : Named(name, folded);
        return folded ? members.AsciiCaseClosure() : members;
    }

    private static CodeUnitSet Named(string name, bool folded) =>
        JavaCharacter(name, folded) ?? Binary(name, folded) ?? Scripted(name) ?? Block(name) ?? Category(Unprefixed(name), folded);

    /// <summary><c>\p{javaLowerCase}</c>, <c>javaUpperCase</c>, <c>javaLetter</c>, <c>javaDigit</c>: what the <c>Character</c> methods of the units say.</summary>
    private static CodeUnitSet? JavaCharacter(string name, bool folded) => name switch
    {
        "javaLowerCase" => folded ? Category("LC", false) : CodeUnitSet.Where(char.IsLower),
        "javaUpperCase" => folded ? Category("LC", false) : CodeUnitSet.Where(char.IsUpper),
        "javaLetter" => CodeUnitSet.Where(char.IsLetter),
        "javaDigit" => CodeUnitSet.Where(char.IsDigit),
        _ => null,
    };

    /// <summary>The binary properties written with <c>Is</c> (names are not case sensitive); null for another name.</summary>
    private static CodeUnitSet? Binary(string name, bool folded)
    {
        if (!name.StartsWith("Is", StringComparison.Ordinal))
        {
            return null;
        }

        return BinaryProperty(name[2..].ToUpperInvariant(), folded);
    }

    private static CodeUnitSet? BinaryProperty(string name, bool folded) => name switch
    {
        "ALPHABETIC" => Category("L", false).Union(Category("Nl", false)),
        "LETTER" => Category("L", false),
        "DIGIT" => Category("Nd", false),
        "WHITE_SPACE" or "WHITESPACE" => WhiteSpace,
        "UPPERCASE" => Category(folded ? "LC" : "Lu", false),
        "LOWERCASE" => Category(folded ? "LC" : "Ll", false),
        "LATIN" or "LATN" => Latin,
        _ => null,
    };

    /// <summary>The script Latin, the only one read (<c>\p{IsLatin}</c>, <c>script=Latin</c>, <c>sc=Latin</c>); null for another name.</summary>
    private static CodeUnitSet? Scripted(string name) =>
        Valued(name, ScriptKeys) is { } script && script.ToUpperInvariant() is "LATIN" or "LATN" ? Latin : null;

    /// <summary>The block Basic Latin, the only one read (<c>\p{InBasicLatin}</c>, <c>block=BasicLatin</c>, <c>blk=...</c>); null for another name.</summary>
    private static CodeUnitSet? Block(string name) =>
        (name.StartsWith("In", StringComparison.Ordinal) ? name[2..] : Valued(name, BlockKeys)) is { } block
        && block.Replace(" ", "", StringComparison.Ordinal).Replace("_", "", StringComparison.Ordinal).Equals("BasicLatin", StringComparison.OrdinalIgnoreCase)
            ? CodeUnitSet.Range('\u0000', '\u007F')
            : null;

    /// <summary>The value of <c>key=value</c> for one of the keys (not case sensitive); null for another name.</summary>
    private static string? Valued(string name, string[] keys) => After(name, keys, StringComparison.OrdinalIgnoreCase);

    /// <summary>The name of a general category without its prefix (<c>general_category=</c>, <c>gc=</c>, <c>Is</c>), tried in that order.</summary>
    private static string Unprefixed(string name) => After(name, CategoryPrefixes, StringComparison.Ordinal) ?? name;

    /// <summary>What follows the first of the prefixes the name starts with; null when it starts with none.</summary>
    private static string? After(string name, string[] prefixes, StringComparison comparison) =>
        prefixes.Where(prefix => name.StartsWith(prefix, comparison)).Select(prefix => name[prefix.Length..]).FirstOrDefault();

    /// <summary>
    /// The units of a general category (<c>Lu</c>) or of a whole group of them (<c>L</c>); <c>LC</c> is the cased letters, and
    /// <c>Lu</c>, <c>Ll</c> and <c>Lt</c> are too when <paramref name="folded"/>.
    /// </summary>
    private static CodeUnitSet Category(string name, bool folded)
    {
        if (folded && name is "Lu" or "Ll" or "Lt")
        {
            return Category("LC", false);
        }

        if (name is "LC")
        {
            return Category("Lu", false).Union(Category("Ll", false)).Union(Category("Lt", false));
        }

        return Categories.Any(category => category.StartsWith(name, StringComparison.Ordinal)) && name.Length is 1 or 2
            ? Computed.GetOrAdd(name, key => CodeUnitSet.Where(unit => Abbreviation(unit).StartsWith(key, StringComparison.Ordinal)))
            : throw new PatternSyntaxException();
    }

    private static string Abbreviation(char unit) => Categories[(int)CharUnicodeInfo.GetUnicodeCategory(unit)];
}
