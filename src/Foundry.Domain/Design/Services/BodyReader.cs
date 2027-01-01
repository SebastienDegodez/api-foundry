using System.Text;

namespace Foundry.Domain.Design;

/// <summary>
/// Foundry's own strict reader of an observed JSON body (RFC 8259), for <c>schema.inference v1</c>: character by
/// character, with no library and no regular expression. Traffic is untrusted (§11 Données): a body longer than
/// <see cref="Longest"/> characters, or one that is not valid JSON, is unreadable, every failure caught. A number is told
/// <c>integer</c> or <c>number</c> by its characters, never converted, so <c>1e99999999999</c> costs nothing. Values
/// nested deeper than <see cref="Deepest"/> levels give their kind, their content skipped by counting brackets, without
/// recursion. A member name longer than <see cref="LongestName"/> characters is skipped; a repeated name keeps its first
/// value. A string its sender masked is <see cref="ObservedKind.Masked"/>.
/// </summary>
internal sealed class BodyReader
{
    internal const int Longest = 1_048_576;
    internal const int Deepest = 16;
    internal const int LongestName = 128;
    private const string Escaped = "\"\\/bfnrt";
    private const string Unescaped = "\"\\/\b\f\n\r\t";
    private const int Hexadecimal = 16;
    private const string HexadecimalDigits = "0123456789abcdef";
    private const int UnicodeDigits = 4;
    private const char LowestCharacter = (char)0x20;
    private const string Spaces = " \t\n\r";

    private readonly Source source;
    private int position;

    private BodyReader(Source source)
    {
        this.source = source;
    }

    private string Text => source.Text;

    /// <summary>The body's value, none when it is too long or not valid JSON.</summary>
    internal static IBodyValue? Read(string text) => Read(new Source(text, Followed: false));

    /// <summary>
    /// Whether the body is valid JSON to its last level, what a reader that goes down into it needs: one nested deeper than
    /// <see cref="Deepest"/> levels is not, its deepest content never being checked.
    /// </summary>
    internal static bool IsWhole(string text) => Read(new Source(text, Followed: true)) is not null;

    private static IBodyValue? Read(Source source)
    {
        if (source.Text.Length > Longest)
        {
            return null;
        }

        try
        {
            return new BodyReader(source).Whole();
        }
        catch (Exception unreadable) when (unreadable is UnreadableBodyException or IndexOutOfRangeException)
        // Stryker disable once Block : an emptied catch ends the method on the default return Stryker adds, null, as this one does
        {
            return null;
        }
    }

    private IBodyValue Whole()
    {
        IBodyValue value = Value(0);
        SkipSpaces();
        Require(position == Text.Length);
        return value;
    }

    private IBodyValue Value(int depth)
    {
        SkipSpaces();
        char first = Text[position];
        if (depth >= Deepest && first is '{' or '[')
        {
            return Skipped(first);
        }

        return first switch
        {
            '{' => Object(depth),
            '[' => Array(depth),
            '"' => String(),
            't' => Literal("true", ObservedKind.Boolean),
            'f' => Literal("false", ObservedKind.Boolean),
            'n' => Literal("null", ObservedKind.Null),
            _ => Number(),
        };
    }

    private BodyObject Object(int depth)
    {
        position++;
        var members = new OrderedDictionary<string, IBodyValue>();
        if (Next('}'))
        {
            return new BodyObject(new BodyMembers(members));
        }

        Member(depth, members);
        while (Next(','))
        {
            Member(depth, members);
        }

        Require(Next('}'));
        return new BodyObject(new BodyMembers(members));
    }

    private void Member(int depth, OrderedDictionary<string, IBodyValue> members)
    {
        SkipSpaces();
        Require(Text[position] == '"');
        string name = Name();
        Require(Next(':'));
        IBodyValue value = Value(depth + 1);
        if (name.Length <= LongestName)
        {
            members.TryAdd(name, value);
        }
    }

    private BodyArray Array(int depth)
    {
        position++;
        var elements = new List<IBodyValue>();
        if (Next(']'))
        {
            return new BodyArray([.. elements]);
        }

        elements.Add(Value(depth + 1));
        while (Next(','))
        {
            elements.Add(Value(depth + 1));
        }

        Require(Next(']'));
        return new BodyArray([.. elements]);
    }

    /// <summary>A string value: masked when <see cref="MaskedText"/> says so.</summary>
    private BodyScalar String()
    {
        int start = position;
        Name();
        bool candidate = position - start <= MaskedText.Longest + 2;
        bool masked = candidate && MaskedText.Masks(new ExampleValue(Text[start..position]));
        return new BodyScalar(masked ? ObservedKind.Masked : ObservedKind.String);
    }

    /// <summary>The string that starts here, its escapes decoded.</summary>
    private string Name()
    {
        position++;
        var name = new StringBuilder();
        char current = Text[position];
        while (current != '"')
        {
            Require(current >= LowestCharacter);
            name.Append(current == '\\' ? EscapedCharacter() : current);
            position++;
            current = Text[position];
        }

        position++;
        return name.ToString();
    }

    /// <summary>The character an escape stands for, the cursor on its last character.</summary>
    private char EscapedCharacter()
    {
        position++;
        char escape = Text[position];
        if (escape == 'u')
        {
            return Unicode();
        }

        int known = Escaped.IndexOf(escape, StringComparison.Ordinal);
        // Stryker disable once Statement : without it Unescaped[-1] raises IndexOutOfRangeException, which Read turns into no value as it does the refusal
        Require(known >= 0);
        return Unescaped[known];
    }

    private char Unicode()
    {
        int code = 0;
        for (int digit = 0; digit < UnicodeDigits; digit++)
        {
            position++;
            int value = HexadecimalDigits.IndexOf(char.ToLowerInvariant(Text[position]), StringComparison.Ordinal);
            Require(value >= 0);
            code = (code * Hexadecimal) + value;
        }

        return (char)code;
    }

    private BodyScalar Literal(string word, ObservedKind kind)
    {
        Require(Text.AsSpan(position).StartsWith(word, StringComparison.Ordinal));
        position += word.Length;
        return new BodyScalar(kind);
    }

    /// <summary>A number, read by its characters only: <c>-? (0 | [1-9][0-9]*) (. [0-9]+)? ([eE] [+-]? [0-9]+)?</c>.</summary>
    private BodyScalar Number()
    {
        Next('-');
        WholePart();
        bool fraction = At('.');
        if (fraction)
        {
            position++;
            Require(Digits() > 0);
        }

        bool exponent = At('e') || At('E');
        if (exponent)
        {
            ExponentPart();
        }

        return new BodyScalar(fraction || exponent ? ObservedKind.Number : ObservedKind.Integer);
    }

    /// <summary><c>0</c> alone, or digits that do not start with <c>0</c>.</summary>
    private void WholePart()
    {
        if (At('0'))
        {
            position++;
            return;
        }

        Require(Digits() > 0);
    }

    private void ExponentPart()
    {
        position++;
        if (At('+') || At('-'))
        {
            position++;
        }

        Require(Digits() > 0);
    }

    /// <summary>Skips the ASCII digits here; how many there were.</summary>
    private int Digits()
    {
        int start = position;
        while (position < Text.Length && char.IsAsciiDigit(Text[position]))
        {
            position++;
        }

        return position - start;
    }

    private bool At(char expected) => position < Text.Length && Text[position] == expected;

    /// <summary>An object or an array nested too deep: its kind, its content skipped by counting brackets outside strings.</summary>
    private BodyScalar Skipped(char first)
    {
        Require(!source.Followed);
        int depth = 0;
        do
        {
            depth += Step();
        }
        while (depth > 0);
        return new BodyScalar(first == '{' ? ObservedKind.Object : ObservedKind.Array);
    }

    /// <summary>Moves past one character or one string; how much deeper it goes.</summary>
    private int Step()
    {
        char current = Text[position];
        if (current == '"')
        {
            Name();
            return 0;
        }

        position++;
        return current switch
        {
            '{' or '[' => 1,
            '}' or ']' => -1,
            _ => 0,
        };
    }

    /// <summary>Skips the expected punctuation, after any space, when it comes next.</summary>
    private bool Next(char expected)
    {
        SkipSpaces();
        bool found = Text.AsSpan(position).StartsWith(expected);
        position += found ? 1 : 0;
        return found;
    }

    private void SkipSpaces()
    {
        while (position < Text.Length && Spaces.Contains(Text[position], StringComparison.Ordinal))
        {
            position++;
        }
    }

    private static void Require(bool valid)
    {
        if (!valid)
        {
            throw new UnreadableBodyException();
        }
    }

    /// <summary>The body, and whether whoever reads it goes down to its last level: nothing of it is then skipped.</summary>
    private sealed record Source(string Text, bool Followed);
}
