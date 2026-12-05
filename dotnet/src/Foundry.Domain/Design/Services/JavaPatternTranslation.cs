using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Foundry.Domain.Design;

/// <summary>
/// A Java regular expression (<c>java.util.regex.Pattern</c>, no flags) written as the .NET one that matches the same
/// texts: user patterns of an OpenAPI contract are Java's dialect, and .NET reads some constructs another way. What is
/// translated: possessive quantifiers (<c>X*+</c> is <c>(?&gt;X*)</c>), <c>\d \w \s \b</c> and <c>\p{Alpha}...</c> read ASCII
/// only, <c>.</c> and <c>$</c> know Java's line terminators, <c>\Q...\E</c>, octal, <c>\x{...}</c> and <c>\cX</c> escapes,
/// named groups (numbered as Java numbers them), nested and intersected character classes (<c>[a-z&amp;&amp;[^aeiou]]</c>, a
/// <c>-[</c> is a literal dash), the inline flags <c>i s m d u</c>. What Java rejects is refused with
/// <see cref="PatternSyntaxException"/>, and so are the constructs with no translation here: the flags <c>x</c> and
/// <c>U</c>, <c>\G</c>, <c>\X</c>, <c>\N{...}</c>, scripts and blocks (<c>\p{IsLatin}</c>), a negated class with
/// <c>&amp;&amp;</c>, a character outside the BMP in a class. Characters are UTF-16 units, as in .NET: a class never matches
/// half of a surrogate pair in Java and may here.
/// </summary>
internal sealed partial class JavaPatternTranslation
{
    private const string Dollar = @"(?=(?:\r\n|[\r\u0085\u2028\u2029]|(?<!\r)\n)?\z)";
    private const string MultilineDollar = @"(?=\z|[\r\u0085\u2028\u2029]|(?<!\r)\n)";
    private const string UnixDollar = @"(?=\n?\z)";
    private const string MultilineUnixDollar = @"(?=\n|\z)";
    private const string MultilineCaret = @"(?!\z)(?:\A|(?<=[\n\u0085\u2028\u2029])|(?<=\r)(?!\n))";
    private const string MultilineUnixCaret = @"(?!\z)(?:\A|(?<=\n))";
    private const string AnyUnit = @"[\u0000-\uFFFF]";
    private const string AnyButLineEnds = @"[^\n\r\u0085\u2028\u2029]";
    private const string LineBreak = @"(?>\r\n|[\n\u000B\f\r\u0085\u2028\u2029])";
    private const string FlagLetters = "idmsuxU";

    private readonly JavaPatternReader reader;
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
        return reader.AtEnd ? translated : throw new PatternSyntaxException();
    }

    [GeneratedRegex("\\\\\\\\|\\\\Q(?<quoted>.*?)(?:\\\\E|\\z)", RegexOptions.Singleline)]
    private static partial Regex Quotation();

    /// <summary><c>\Q...\E</c> rewritten as escaped characters, as Java does before it reads the pattern.</summary>
    private static string Unquoted(string java) =>
        Quotation().Replace(java, match => match.Groups["quoted"].Success ? string.Concat(match.Groups["quoted"].Value.Select(Escaped)) : match.Value);

    private static string Escaped(char character) =>
        char.IsAscii(character) && !char.IsAsciiLetterOrDigit(character) ? "\\" + character : character.ToString();

    private string Alternation(ModeScope modes)
    {
        var branches = new List<string> { Sequence(modes) };
        while (reader.Skip('|'))
        {
            branches.Add(Sequence(modes));
        }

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

    /// <summary>The atom with the quantifier that follows it, if any; a possessive one is written as an atomic group.</summary>
    private string Quantifier(string atom)
    {
        var quantifier = Count();
        return quantifier is null ? atom : reader.Skip('+') ? "(?>" + atom + quantifier + ")" : atom + quantifier + (reader.Skip('?') ? "?" : "");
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
        var counts = reader.UpTo('}');
        return Bounds().IsMatch(counts) ? counts : throw new PatternSyntaxException();
    }

    [GeneratedRegex("\\A[0-9]+(?:,[0-9]*)?\\z")]
    private static partial Regex Bounds();

    private string Atom(ModeScope modes) => reader.Next() switch
    {
        '(' => Group(modes),
        '[' => ClassAtom(),
        '\\' => Escape(modes),
        '.' => Dot(modes),
        '^' => Caret(modes),
        '$' => EndOfLine(modes),
        '*' or '+' or '?' or '{' => throw new PatternSyntaxException(),
        var character when char.IsHighSurrogate(character) && reader.Peek(0) is { } low && char.IsLowSurrogate(low) => "(?:" + Literal(character) + Literal(reader.Next()) + ")",
        var character => Literal(character),
    };

    private static string Literal(char character) =>
        char.IsAsciiLetterOrDigit(character) || character > '\u007F' ? character.ToString() : "\\u" + ((int)character).ToString("X4", CultureInfo.InvariantCulture);

    private static string Literals(string text) =>
        text.Length == 1 ? Literal(text[0]) : "(?:" + string.Concat(text.Select(Literal)) + ")";

    private static string Dot(ModeScope modes) =>
        modes.Has(LineModes.DotAll) ? AnyUnit : modes.Has(LineModes.UnixLines) ? @"[^\n]" : AnyButLineEnds;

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
    /// <c>(?flags)</c> or <c>(?flags:X)</c>: the first flag is read. Only <c>i</c> is left to .NET (its case folding is
    /// Unicode wide where Java's is ASCII); <c>s m d</c> change the translation of <c>. ^ $</c> from here to the end of
    /// the group; <c>u</c> is ignored; <c>x</c> and <c>U</c> turned on are refused.
    /// </summary>
    private string Flags(char first, ModeScope modes)
    {
        var written = first + reader.TakeWhile(IsFlag);
        var sides = written.Split('-');
        var valid = sides.Length <= 2 && written.All(IsFlag) && !sides[0].Any(character => character is 'x' or 'U');
        var (on, off) = valid ? (sides[0], sides.Length == 2 ? sides[1] : "") : throw new PatternSyntaxException();
        var dotnet = (on.Contains('i', StringComparison.Ordinal) ? "i" : "") + (off.Contains('i', StringComparison.Ordinal) ? "-i" : "");
        return reader.Next() switch
        {
            ')' => InlineFlags(modes, on, off, dotnet),
            ':' => ScopedFlags(modes, on, off, dotnet),
            _ => throw new PatternSyntaxException(),
        };
    }

    private static bool IsFlag(char character) => character == '-' || FlagLetters.Contains(character, StringComparison.Ordinal);

    private static string InlineFlags(ModeScope modes, string on, string off, string dotnet)
    {
        modes.Apply(Modes(on), Modes(off));
        return dotnet.Length == 0 ? "" : "(?" + dotnet + ")";
    }

    private string ScopedFlags(ModeScope modes, string on, string off, string dotnet)
    {
        var scope = modes.Copy();
        scope.Apply(Modes(on), Modes(off));
        var inner = Alternation(scope);
        reader.Expect(')');
        return "(?" + dotnet + ":" + inner + ")";
    }

    private static LineModes Modes(string flags) =>
        (flags.Contains('s', StringComparison.Ordinal) ? LineModes.DotAll : LineModes.None)
        | (flags.Contains('m', StringComparison.Ordinal) ? LineModes.Multiline : LineModes.None)
        | (flags.Contains('d', StringComparison.Ordinal) ? LineModes.UnixLines : LineModes.None);

    private string Escape(ModeScope modes)
    {
        var escaped = reader.Next();
        return ClassEscapes.Of(escaped, reader)?.Written()
            ?? Anchor(escaped, modes)
            ?? Reference(escaped)
            ?? (SingleEscape(escaped) is { } text ? Literals(text) : Literal(PlainCharacter(escaped)));
    }

    /// <summary>A word boundary (ASCII words, as Java 19 and later), the start, the end, a line break; null for another escape.</summary>
    private static string? Anchor(char escaped, ModeScope modes) => escaped switch
    {
        'b' => "(?:(?<=" + ClassEscapes.WordClass + ")(?!" + ClassEscapes.WordClass + ")|(?<!" + ClassEscapes.WordClass + ")(?=" + ClassEscapes.WordClass + "))",
        'B' => "(?:(?<=" + ClassEscapes.WordClass + ")(?=" + ClassEscapes.WordClass + ")|(?<!" + ClassEscapes.WordClass + ")(?!" + ClassEscapes.WordClass + "))",
        'A' => @"\A",
        'z' => @"\z",
        'Z' => modes.Has(LineModes.UnixLines) ? UnixDollar : Dollar,
        'R' => LineBreak,
        _ => null,
    };

    /// <summary>A back-reference to a group by number (<c>\1</c>) or name (<c>\k&lt;name&gt;</c>); null for another escape.</summary>
    private string? Reference(char escaped) => escaped switch
    {
        >= '1' and <= '9' => @"(?:\" + Number(escaped - '0') + ")",
        'k' => reader.Skip('<') ? @"(?:\" + groups.Number(reader.UpTo('>')) + ")" : throw new PatternSyntaxException(),
        _ => null,
    };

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
        'u' => ((char)int.Parse(reader.Take(4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture)).ToString(),
        'c' => ((char)(reader.Next() ^ 64)).ToString(),
        _ => null,
    };

    /// <summary>Java's octal escape after <c>\0</c>: one digit, then up to two more when the first is at most 3, else one.</summary>
    private int Octal()
    {
        var first = OctalDigit() ?? throw new PatternSyntaxException();
        return MoreOctal(first, first > 3 ? 1 : 2);
    }

    private int MoreOctal(int value, int remaining) =>
        remaining > 0 && OctalDigit() is { } next ? MoreOctal((value * 8) + next, remaining - 1) : value;

    private int? OctalDigit() => reader.Peek(0) is { } next && next is >= '0' and <= '7' ? reader.Next() - '0' : null;

    /// <summary><c>\xhh</c> or <c>\x{h...h}</c>, a code point of at most 0x10FFFF.</summary>
    private string Hexadecimal()
    {
        var digits = reader.Skip('{') ? reader.UpTo('}') : reader.Take(2);
        var valid = digits.Length is > 0 and <= 8 && digits.All(char.IsAsciiHexDigit);
        var point = valid ? long.Parse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture) : long.MaxValue;
        return point <= 0x10FFFF && !(point is >= 0xD800 and <= 0xDFFF) ? char.ConvertFromUtf32((int)point) : throw new PatternSyntaxException();
    }

    /// <summary>An escaped character that stands for itself; an ASCII letter Java does not define is refused.</summary>
    private static char PlainCharacter(char escaped) =>
        char.IsAsciiLetterOrDigit(escaped) ? throw new PatternSyntaxException() : escaped;

    private string ClassAtom()
    {
        var negated = reader.Skip('^');
        var body = ClassBody();
        return negated && body.Intersected ? throw new PatternSyntaxException() : body.Set.Class(negated);
    }

    /// <summary>The union of the operands of a class (between <c>&amp;&amp;</c>), up to the closing bracket.</summary>
    private ClassContent ClassBody()
    {
        var first = reader.Skip(']') ? CodeUnitSet.Of("]") : CodeUnitSet.Empty;
        var operands = new List<CodeUnitSet> { Operand(first) };
        while (reader.At("&&"))
        {
            reader.Take(2);
            operands.Add(Operand(CodeUnitSet.Empty));
        }

        reader.Expect(']');
        return operands.Count > 1 && operands.Any(operand => operand.IsEmpty)
            ? throw new PatternSyntaxException()
            : new ClassContent(operands.Aggregate((left, right) => left.Intersect(right)), operands.Count > 1);
    }

    private CodeUnitSet Operand(CodeUnitSet seed)
    {
        var members = seed;
        while (!reader.At(']') && !reader.At("&&"))
        {
            members = members.Union(Item());
        }

        return members;
    }

    /// <summary>One item of a class: a character, a range, an escape that stands for a set, a nested class.</summary>
    private CodeUnitSet Item()
    {
        var item = reader.Next() switch
        {
            '[' => new ClassItem(Nested(), null),
            '\\' => EscapeInClass(),
            var character => new ClassItem(CodeUnitSet.Of(Unit(character).ToString()), Unit(character)),
        };
        return item.Single is { } start && reader.At('-') && reader.Peek(1) is not ('[' or ']') ? Range(start) : item.Set;
    }

    private CodeUnitSet Range(char start)
    {
        reader.Expect('-');
        var next = reader.Next();
        var end = next == '\\' ? EscapeInClass().Single ?? throw new PatternSyntaxException() : Unit(next);
        return end < start ? throw new PatternSyntaxException() : CodeUnitSet.Range(start, end);
    }

    private CodeUnitSet Nested()
    {
        var negated = reader.Skip('^');
        var body = ClassBody();
        return negated && body.Intersected ? throw new PatternSyntaxException() : negated ? body.Set.Complement() : body.Set;
    }

    private static char Unit(char character) => char.IsSurrogate(character) ? throw new PatternSyntaxException() : character;

    private ClassItem EscapeInClass()
    {
        var escaped = reader.Next();
        return ClassEscapes.Of(escaped, reader) is { } set
            ? new ClassItem(set.Members(), null)
            : SingleUnit(SingleEscape(escaped) ?? PlainCharacter(escaped).ToString());
    }

    private static ClassItem SingleUnit(string text)
    {
        var unit = text.Length == 1 ? Unit(text[0]) : throw new PatternSyntaxException();
        return new ClassItem(CodeUnitSet.Of(unit.ToString()), unit);
    }

    private sealed record ClassContent(CodeUnitSet Set, bool Intersected);

    private sealed record ClassItem(CodeUnitSet Set, char? Single);
}
