using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Foundry.Domain.SharedKernel;

/// <summary>
/// A Java regular expression (<c>java.util.regex.Pattern</c>, no flags) written as the .NET one that matches the same
/// texts: user patterns of an OpenAPI contract are Java's dialect, and .NET reads some constructs another way. What is
/// translated: possessive quantifiers (<c>X*+</c> is <c>(?&gt;X*)</c>), <c>\d \w \s \b</c> and <c>\p{Alpha}...</c> read ASCII
/// only, <c>.</c> and <c>$</c> know Java's line terminators, <c>\Q...\E</c>, octal, <c>\x{...}</c> and <c>\cX</c> escapes,
/// named groups (numbered as Java numbers them), nested and intersected character classes (<c>[a-z&amp;&amp;[^aeiou]]</c>, a
/// <c>-[</c> is a literal dash), the inline flags <c>i s m d u x</c> (<c>(?i)</c> without <c>u</c> folds ASCII letters only, as
/// Java does: the translation writes both cases itself and leaves <c>i</c> to .NET only with <c>u</c>), a back-reference to
/// a group that does not exist (it never matches), a brace quantifier stacked on another (it repeats nothing).
/// Java reads code points: <c>.</c> and every class that holds the code points above U+FFFF (a negated class, <c>\W</c>,
/// <c>\P{L}</c>) take a surrogate pair as one character. What Java rejects is refused with <see cref="PatternSyntaxException"/>,
/// and so are the constructs with no translation here: the flag <c>U</c>, <c>\G</c>, <c>\X</c>, <c>\N{...}</c>, scripts other
/// than Latin and blocks other than Basic Latin, a character outside the BMP in a class, and a pattern nested deeper than
/// <see cref="JavaPatternReader.MaximumDepth"/>. Known differences: a class written with supplementary members
/// (<c>\p{L}</c> on U+1D49C) never matches them, and a negated one matches them all.
/// </summary>
internal sealed partial class JavaPatternTranslation
{
    private const string Dollar = @"(?=(?:\r\n|[\r\u0085\u2028\u2029]|(?<!\r)\n)?\z)";
    private const string MultilineDollar = @"(?=\z|[\r\u0085\u2028\u2029]|(?<!\r)\n)";
    private const string UnixDollar = @"(?=\n?\z)";
    private const string MultilineUnixDollar = @"(?=\n|\z)";
    private const string MultilineCaret = @"(?!\z)(?:\A|(?<=[\n\u0085\u2028\u2029])|(?<=\r)(?!\n))";
    private const string MultilineUnixCaret = @"(?!\z)(?:\A|(?<=\n))";
    private const string AtomicLineBreak = @"(?>\r\n|[\n\u000B\f\r\u0085\u2028\u2029])";
    private const string NeverMatches = "(?!)";
    private const string LineBreak = @"(?:\r\n|[\n\u000B\f\r\u0085\u2028\u2029])";
    private const string FlagLetters = "idmsuxU";

    private static readonly string AnyCodePoint = CodeUnitSet.Everything.Class(false);
    private static readonly string AnyButLineEnds = CodeUnitSet.Of("\n\r\u0085\u2028\u2029").Class(true);
    private static readonly string AnyButNewLine = CodeUnitSet.Of("\n").Class(true);
    private static readonly string AtWordEdge = "(?:(?<=" + ClassEscapes.WordClass + ")(?!" + ClassEscapes.WordClass + ")|(?<!" + ClassEscapes.WordClass + ")(?=" + ClassEscapes.WordClass + "))";
    private static readonly string NotAtWordEdge = "(?:(?<=" + ClassEscapes.WordClass + ")(?=" + ClassEscapes.WordClass + ")|(?<!" + ClassEscapes.WordClass + ")(?!" + ClassEscapes.WordClass + "))";

    private JavaPatternReader reader;
    private readonly CaptureGroups groups = new();

    private JavaPatternTranslation(string java)
    {
        reader = new JavaPatternReader(Unquoted(java));
    }

    /// <summary>The .NET pattern of the Java pattern; a pattern Java refuses, or not translated, is refused.</summary>
    internal static string Of(string java) => new JavaPatternTranslation(java).Whole();

    private string Whole()
    {
        var translated = Alternation(new ModeScope(LineModes.None));
        return reader.AtEnd ? References().Replace(translated, Reference) : throw new PatternSyntaxException();
    }

    /// <summary>A back-reference as it is written while its group may still come: the marker, the kind, the number.</summary>
    [GeneratedRegex("([\u0001\u0003])([0-9]+)\u0002")]
    private static partial Regex References();

    /// <summary>
    /// The back-reference once every group is known: a number past the last group is a reference Java compiles and never
    /// satisfies; one that ignores case (ASCII only) is written with .NET's <c>i</c> around it.
    /// </summary>
    private string Reference(Match marker) =>
        int.Parse(marker.Groups[2].Value, NumberStyles.None, CultureInfo.InvariantCulture) > groups.Count ? NeverMatches
        : (marker.Groups[1].Value == "\u0003" ? "(?i:" : "(?:") + "\\" + marker.Groups[2].Value + ")";

    [GeneratedRegex("\\\\\\\\|\\\\Q(?<quoted>.*?)(?:\\\\E|\\z)", RegexOptions.Singleline)]
    private static partial Regex Quotation();

    /// <summary><c>\Q...\E</c> rewritten as escaped characters, as Java does before it reads the pattern.</summary>
    private static string Unquoted(string java) =>
        Quotation().Replace(java, match => match.Groups["quoted"].Success ? string.Concat(match.Groups["quoted"].Value.Select(Escaped)) : match.Value);

    private static string Escaped(char character) =>
        char.IsAscii(character) && !char.IsAsciiLetterOrDigit(character) ? "\\" + character : character.ToString();

    private string Alternation(ModeScope modes)
    {
        reader.Enter();
        var branches = new List<string> { Sequence(modes) };
        while (reader.Skip('|'))
        {
            branches.Add(Sequence(modes));
        }

        reader.Leave();
        return string.Join('|', branches);
    }

    private string Sequence(ModeScope modes)
    {
        var parts = new StringBuilder();
        while (!reader.AtEnd && !reader.At('|') && !reader.At(')'))
        {
            parts.Append(Quantified(modes));
        }

        return parts.ToString();
    }

    private string Quantified(ModeScope modes)
    {
        var atom = Atom(modes);
        return atom.Length == 0 && AtQuantifier() ? throw new PatternSyntaxException() : Quantifier(atom);
    }

    private bool AtQuantifier() => reader.At('*') || reader.At('+') || reader.At('?') || reader.At('{');

    /// <summary>
    /// The atom with the quantifier that follows it, if any; a possessive one is written as an atomic group. A repeated <c>\R</c>
    /// never gives back the line feed of a <c>\r\n</c> (Java matches it without backtracking when it is quantified).
    /// </summary>
    private string Quantifier(string atom)
    {
        var quantifier = Count();
        var repeated = atom == LineBreak ? AtomicLineBreak : atom;
        var quantified = quantifier is null ? atom : reader.Skip('+') ? "(?>" + repeated + quantifier + ")" : repeated + quantifier + (reader.Skip('?') ? "?" : "");
        return quantifier is null ? quantified : IgnoringStackedBraces(quantified);
    }

    /// <summary>
    /// Java reads a <c>{n}</c> after a quantifier as a quantifier of nothing (an empty atom): it repeats nothing, and is read
    /// and dropped here.
    /// </summary>
    private string IgnoringStackedBraces(string quantified)
    {
        while (reader.Skip('{'))
        {
            Braces();
            _ = reader.Skip('?') || reader.Skip('+');
        }

        return quantified;
    }

    /// <summary><c>*</c>, <c>+</c>, <c>?</c> or <c>{n}</c>, <c>{n,}</c>, <c>{n,m}</c>; none when no quantifier comes next.</summary>
    private string? Count() =>
        reader.Skip('*') ? "*"
        : reader.Skip('+') ? "+"
        : reader.Skip('?') ? "?"
        : reader.Skip('{') ? "{" + Braces() + "}"
        : null;

    private string Braces()
    {
        var written = reader.UpTo('}');
        var counts = reader.IgnoresComments ? string.Concat(written.Where(character => character is not (' ' or '\t' or '\n' or '\u000B' or '\f' or '\r'))) : written;
        return Bounds().IsMatch(counts) ? counts : throw new PatternSyntaxException();
    }

    [GeneratedRegex("\\A[0-9]+(?:,[0-9]*)?\\z")]
    private static partial Regex Bounds();

    private string Atom(ModeScope modes) => reader.Next() switch
    {
        '(' => Group(modes),
        '[' => ClassAtom(modes),
        '\\' => Escape(modes),
        '.' => Dot(modes),
        '^' => Caret(modes),
        '$' => EndOfLine(modes),
        '*' or '+' or '?' or '{' => throw new PatternSyntaxException(),
        var character when char.IsHighSurrogate(character) && reader.Peek(0) is { } low && char.IsLowSurrogate(low) => "(?:" + Literal(character, modes) + Literal(reader.Next(), modes) + ")",
        var character => Literal(character, modes),
    };

    /// <summary>A character that stands for itself; an ASCII letter is written with both its cases when case is ignored (ASCII only).</summary>
    private static string Literal(char character, ModeScope modes) =>
        modes.FoldsAscii && char.IsAsciiLetter(character) ? "[" + char.ToUpperInvariant(character) + char.ToLowerInvariant(character) + "]"
        : char.IsAsciiLetterOrDigit(character) || (character > '\u007F' && !char.IsSurrogate(character)) ? character.ToString()
        : "\\u" + ((int)character).ToString("X4", CultureInfo.InvariantCulture);

    private static string Literals(string text, ModeScope modes) =>
        text.Length == 1 ? Literal(text[0], modes) : "(?:" + string.Concat(text.Select(character => Literal(character, modes))) + ")";

    private static string Dot(ModeScope modes) =>
        modes.Has(LineModes.DotAll) ? AnyCodePoint : modes.Has(LineModes.UnixLines) ? AnyButNewLine : AnyButLineEnds;

    private static string Caret(ModeScope modes) => (modes.Has(LineModes.Multiline), modes.Has(LineModes.UnixLines)) switch
    {
        (false, _) => @"\A",
        (true, false) => MultilineCaret,
        (true, true) => MultilineUnixCaret,
    };

    private static string EndOfLine(ModeScope modes) => (modes.Has(LineModes.Multiline), modes.Has(LineModes.UnixLines)) switch
    {
        (false, false) => Dollar,
        (false, true) => UnixDollar,
        (true, false) => MultilineDollar,
        (true, true) => MultilineUnixDollar,
    };

    private string Group(ModeScope modes)
    {
        if (!reader.Skip('?'))
        {
            groups.Open(null);
            return "(" + Inside(modes) + ")";
        }

        return reader.Next() switch
        {
            ')' => "",
            ':' => "(?:" + Inside(modes) + ")",
            '=' => "(?=" + Inside(modes) + ")",
            '!' => "(?!" + Inside(modes) + ")",
            '>' => "(?>" + Inside(modes) + ")",
            '<' => Angle(modes),
            var flag => Flags(flag, modes),
        };
    }

    private string Inside(ModeScope modes)
    {
        var inner = Alternation(modes.Copy());
        reader = reader.WithComments(modes.Has(LineModes.Comments));
        reader.Expect(')');
        return inner;
    }

    /// <summary>A look-behind, or a named group, after <c>(?&lt;</c>.</summary>
    private string Angle(ModeScope modes)
    {
        if (reader.Skip('='))
        {
            return "(?<=" + Inside(modes) + ")";
        }

        if (reader.Skip('!'))
        {
            return "(?<!" + Inside(modes) + ")";
        }

        var name = reader.UpTo('>');
        groups.Open(GroupName().IsMatch(name) ? name : throw new PatternSyntaxException());
        return "(" + Inside(modes) + ")";
    }

    [GeneratedRegex("\\A[A-Za-z][A-Za-z0-9]*\\z")]
    private static partial Regex GroupName();

    /// <summary>
    /// <c>(?flags)</c> or <c>(?flags:X)</c>: the first flag is read. Only a case folding that is Unicode wide (<c>iu</c>) is left
    /// to .NET; <c>i</c> alone is written out (Java folds ASCII letters only). The other flags change the translation from here
    /// to the end of the group; <c>U</c> turned on is refused.
    /// </summary>
    private string Flags(char first, ModeScope modes)
    {
        var written = first + reader.TakeWhile(IsFlag);
        var sides = written.Split('-');
        var valid = sides.Length <= 2 && written.All(IsFlag) && !sides[0].Contains('U', StringComparison.Ordinal);
        var (on, off) = valid ? (sides[0], sides.Length == 2 ? sides[1] : "") : throw new PatternSyntaxException();
        return reader.Next() switch
        {
            ')' => InlineFlags(modes, on, off),
            ':' => ScopedFlags(modes, on, off),
            _ => throw new PatternSyntaxException(),
        };
    }

    private static bool IsFlag(char character) => character == '-' || FlagLetters.Contains(character, StringComparison.Ordinal);

    private string InlineFlags(ModeScope modes, string on, string off)
    {
        var before = modes.FoldsUnicode;
        modes.Apply(Modes(on), Modes(off));
        reader = reader.WithComments(modes.Has(LineModes.Comments));
        return before == modes.FoldsUnicode ? "" : modes.FoldsUnicode ? "(?i)" : "(?-i)";
    }

    private string ScopedFlags(ModeScope modes, string on, string off)
    {
        var scope = modes.Copy();
        scope.Apply(Modes(on), Modes(off));
        reader = reader.WithComments(scope.Has(LineModes.Comments));
        var inner = Alternation(scope);
        reader = reader.WithComments(modes.Has(LineModes.Comments));
        reader.Expect(')');
        return "(?" + (modes.FoldsUnicode == scope.FoldsUnicode ? "" : scope.FoldsUnicode ? "i" : "-i") + ":" + inner + ")";
    }

    private static LineModes Modes(string flags) =>
        (flags.Contains('s', StringComparison.Ordinal) ? LineModes.DotAll : LineModes.None)
        | (flags.Contains('m', StringComparison.Ordinal) ? LineModes.Multiline : LineModes.None)
        | (flags.Contains('d', StringComparison.Ordinal) ? LineModes.UnixLines : LineModes.None)
        | (flags.Contains('i', StringComparison.Ordinal) ? LineModes.IgnoreCase : LineModes.None)
        | (flags.Contains('u', StringComparison.Ordinal) ? LineModes.UnicodeCase : LineModes.None)
        | (flags.Contains('x', StringComparison.Ordinal) ? LineModes.Comments : LineModes.None);

    private string Escape(ModeScope modes)
    {
        var escaped = reader.NextEscaped();
        return ClassEscapes.Of(escaped, reader, modes.Has(LineModes.IgnoreCase))?.Written()
            ?? Anchor(escaped, modes)
            ?? BackReference(escaped, modes)
            ?? (SingleEscape(escaped) is { } text ? Literals(text, modes) : Literal(PlainCharacter(escaped), modes));
    }

    /// <summary>A word boundary (ASCII words, as Java 19 and later), the start, the end, a line break; null for another escape.</summary>
    private static string? Anchor(char escaped, ModeScope modes) => escaped switch
    {
        'b' => AtWordEdge,
        'B' => NotAtWordEdge,
        'A' => @"\A",
        'z' => @"\z",
        'Z' => modes.Has(LineModes.UnixLines) ? UnixDollar : Dollar,
        'R' => LineBreak,
        _ => null,
    };

    /// <summary>
    /// A back-reference to a group by number (<c>\1</c>) or name (<c>\k&lt;name&gt;</c>); null for another escape. It is written as
    /// a marker, settled by <see cref="Reference"/> once the groups are all known.
    /// </summary>
    private string? BackReference(char escaped, ModeScope modes) => escaped switch
    {
        >= '1' and <= '9' => Marker(Number(escaped - '0'), modes),
        'k' => reader.Skip('<') ? Marker(groups.Number(reader.UpTo('>')), modes) : throw new PatternSyntaxException(),
        _ => null,
    };

    private static string Marker(int number, ModeScope modes) =>
        (modes.FoldsAscii ? "\u0003" : "\u0001") + number.ToString(CultureInfo.InvariantCulture) + "\u0002";

    /// <summary>The number of a back-reference: more digits are read while they name a group already opened, as in Java.</summary>
    private int Number(int first) =>
        reader.Peek(0) is { } next && char.IsAsciiDigit(next) && (first * 10) + (next - '0') <= groups.Count
            ? Number((first * 10) + (reader.Next() - '0'))
            : first;

    /// <summary>The text of an escape that stands for one character (<c>\t \x41 \u00e9 \cA \012</c>); null for another escape.</summary>
    private string? SingleEscape(char escaped) => escaped switch
    {
        't' => "\t",
        'n' => "\n",
        'r' => "\r",
        'f' => "\f",
        'a' => "\u0007",
        'e' => "\u001B",
        '0' => char.ConvertFromUtf32(Octal()),
        'x' => Hexadecimal(),
        'u' => UnicodeUnit(),
        'c' => ((char)(reader.Next() ^ 64)).ToString(),
        _ => null,
    };

    /// <summary><c>\uhhhh</c>: exactly four ASCII hexadecimal digits.</summary>
    private string UnicodeUnit()
    {
        var digits = reader.Take(4);
        return digits.All(char.IsAsciiHexDigit) ? ((char)int.Parse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture)).ToString() : throw new PatternSyntaxException();
    }

    /// <summary>Java's octal escape after <c>\0</c>: one digit, then up to two more when the first is at most 3, else one.</summary>
    private int Octal()
    {
        var first = OctalDigit() ?? throw new PatternSyntaxException();
        return MoreOctal(first, first > 3 ? 1 : 2);
    }

    private int MoreOctal(int value, int remaining) =>
        remaining > 0 && OctalDigit() is { } next ? MoreOctal((value * 8) + next, remaining - 1) : value;

    private int? OctalDigit() => reader.Peek(0) is { } next && next is >= '0' and <= '7' ? reader.Next() - '0' : null;

    /// <summary><c>\xhh</c> or <c>\x{h...h}</c>, a code point of at most 0x10FFFF (a lone surrogate included).</summary>
    private string Hexadecimal()
    {
        var digits = reader.Skip('{') ? reader.UpTo('}') : reader.Take(2);
        var valid = digits.Length is > 0 and <= 8 && digits.All(char.IsAsciiHexDigit);
        var point = valid ? long.Parse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture) : long.MaxValue;
        return point switch
        {
            <= 0xFFFF => ((char)point).ToString(),
            <= 0x10FFFF => char.ConvertFromUtf32((int)point),
            _ => throw new PatternSyntaxException(),
        };
    }

    /// <summary>An escaped character that stands for itself; an ASCII letter Java does not define is refused.</summary>
    private static char PlainCharacter(char escaped) =>
        char.IsAsciiLetterOrDigit(escaped) ? throw new PatternSyntaxException() : escaped;

    private string ClassAtom(ModeScope modes)
    {
        var negated = reader.Skip('^');
        return ClassBody(modes).Class(negated);
    }

    /// <summary>
    /// The intersection of the operands of a class (between <c>&amp;&amp;</c>), up to the closing bracket. An operand with
    /// nothing written is ignored, as Java does (<c>[a&amp;&amp;]</c> is <c>[a]</c>).
    /// </summary>
    private CodeUnitSet ClassBody(ModeScope modes)
    {
        reader.Enter();
        var first = reader.Skip(']') ? CodeUnitSet.Of("]") : null;
        var operands = new List<CodeUnitSet?> { Operand(first, modes) };
        while (reader.At("&&"))
        {
            reader.Take(2);
            operands.Add(Operand(null, modes));
        }

        reader.Expect(']');
        reader.Leave();
        var written = operands.OfType<CodeUnitSet>().ToList();
        return written.Count == 0 ? CodeUnitSet.Empty : written.Aggregate((left, right) => left.Intersect(right));
    }

    /// <summary>The union of the items of an operand; none when nothing is written. With <c>(?i)</c> it holds both cases of its ASCII letters.</summary>
    private CodeUnitSet? Operand(CodeUnitSet? seed, ModeScope modes)
    {
        var members = seed;
        while (!reader.At(']') && !reader.At("&&"))
        {
            members = members is null ? Item(modes) : members.Union(Item(modes));
        }

        return members is not null && modes.Has(LineModes.IgnoreCase) ? members.AsciiCaseClosure() : members;
    }

    /// <summary>One item of a class: a character, a range, an escape that stands for a set, a nested class.</summary>
    private CodeUnitSet Item(ModeScope modes)
    {
        var item = reader.Next() switch
        {
            '[' => new ClassItem(Nested(modes), null),
            '\\' => EscapeInClass(modes),
            var character => new ClassItem(CodeUnitSet.Of(Unit(character).ToString()), Unit(character)),
        };
        return item.Single is { } start && reader.At('-') && reader.Peek(1) is not ('[' or ']') ? Range(start, modes) : item.Set;
    }

    private CodeUnitSet Range(char start, ModeScope modes)
    {
        reader.Expect('-');
        var next = reader.Next();
        var end = next == '\\' ? EscapeInClass(modes).Single ?? throw new PatternSyntaxException() : Unit(next);
        return end < start ? throw new PatternSyntaxException() : CodeUnitSet.Range(start, end);
    }

    private CodeUnitSet Nested(ModeScope modes)
    {
        var negated = reader.Skip('^');
        var body = ClassBody(modes);
        return negated ? body.Complement() : body;
    }

    private static char Unit(char character) => char.IsSurrogate(character) ? throw new PatternSyntaxException() : character;

    private ClassItem EscapeInClass(ModeScope modes)
    {
        var escaped = reader.NextEscaped();
        return ClassEscapes.Of(escaped, reader, modes.Has(LineModes.IgnoreCase)) is { } set
            ? new ClassItem(set.Members(), null)
            : SingleUnit(SingleEscape(escaped) ?? PlainCharacter(escaped).ToString());
    }

    private static ClassItem SingleUnit(string text)
    {
        var unit = text.Length == 1 ? Unit(text[0]) : throw new PatternSyntaxException();
        return new ClassItem(CodeUnitSet.Of(unit.ToString()), unit);
    }

    private sealed record ClassItem(CodeUnitSet Set, char? Single);
}
