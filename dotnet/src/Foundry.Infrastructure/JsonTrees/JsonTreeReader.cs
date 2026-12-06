using System.Globalization;
using System.Numerics;
using System.Text;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.JsonTrees;

/// <summary>
/// Reads the first JSON value of a text as Jackson 2.21 does with its defaults (strict JSON, no comment, no trailing comma,
/// no leading zero, no <c>NaN</c>; at most 1000 levels, 1000 characters in a number, 20 million in a string, 50000 in a name):
/// what follows that first value is not read. Anything else is a <see cref="FormatException"/>.
/// </summary>
internal sealed class JsonTreeReader(string json, bool exactDecimals = false)
{
    private const int MaxDepth = 1000;
    private const int MaxNumber = 1000;
    private const int MaxText = 20_000_000;
    private const int MaxName = 50_000;

    private int position;

    public JsonTree First()
    {
        SkipSpace();
        if (position >= json.Length)
        {
            return JsonTree.Missing;
        }
        var start = position;
        var value = Value(1);
        var number = json[start] is '-' or (>= '0' and <= '9');
        if (number && position < json.Length && !IsSpace(json[position]))
        {
            throw Broken("Expected space separating root-level values");
        }
        return value;
    }

    private JsonTree Value(int depth) => position >= json.Length ? throw Broken("Unexpected end-of-input") : json[position] switch
    {
        '{' => Members(depth),
        '[' => Elements(depth),
        '"' => JsonTree.Of(Text(MaxText)),
        't' => Literal("true", JsonTree.True),
        'f' => Literal("false", JsonTree.False),
        'n' => Literal("null", JsonTree.Null),
        '-' or (>= '0' and <= '9') => Number(),
        _ => throw Broken("Unexpected character"),
    };

    private JsonTree Members(int depth)
    {
        Deeper(depth);
        position++;
        var members = new Dictionary<string, JsonTree>();
        SkipSpace();
        if (Take('}'))
        {
            return JsonTree.Of(members);
        }
        do
        {
            SkipSpace();
            var name = position < json.Length && json[position] == '"' ? Text(MaxName) : throw Broken("Expected a name");
            SkipSpace();
            Expect(':');
            SkipSpace();
            members[name] = Value(depth + 1);
            SkipSpace();
        }
        while (Take(','));
        Expect('}');
        return JsonTree.Of(members);
    }

    private JsonTree Elements(int depth)
    {
        Deeper(depth);
        position++;
        var items = new List<JsonTree>();
        SkipSpace();
        if (Take(']'))
        {
            return JsonTree.Of(items);
        }
        do
        {
            SkipSpace();
            items.Add(Value(depth + 1));
            SkipSpace();
        }
        while (Take(','));
        Expect(']');
        return JsonTree.Of(items);
    }

    private JsonTree Literal(string word, JsonTree value)
    {
        if (string.CompareOrdinal(json, position, word, 0, word.Length) != 0)
        {
            throw Broken("Unrecognized token");
        }
        position += word.Length;
        if (position < json.Length && ContinuesAWord(json[position]))
        {
            throw Broken("Unrecognized token");
        }
        return value;
    }

    /// <summary>
    /// What Jackson refuses right after <c>true</c>, <c>false</c> or <c>null</c>: any character from <c>0</c> up, other than
    /// <c>]</c> and <c>}</c>, that may be part of a Java identifier (<c>Character.isJavaIdentifierPart</c>).
    /// </summary>
    private static bool ContinuesAWord(char character) =>
        character >= '0' && character is not (']' or '}') && (char.GetUnicodeCategory(character) is
            UnicodeCategory.UppercaseLetter or UnicodeCategory.LowercaseLetter or UnicodeCategory.TitlecaseLetter
            or UnicodeCategory.ModifierLetter or UnicodeCategory.OtherLetter or UnicodeCategory.DecimalDigitNumber
            or UnicodeCategory.LetterNumber or UnicodeCategory.CurrencySymbol or UnicodeCategory.ConnectorPunctuation
            or UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.Format
            || (character >= '\u007F' && character <= '\u009F'));

    private JsonTree Number()
    {
        var start = position;
        var real = false;
        Take('-');
        Digits(leadingZeroAlone: true);
        if (Take('.'))
        {
            real = true;
            Digits(leadingZeroAlone: false);
        }
        if (position < json.Length && json[position] is 'e' or 'E')
        {
            real = true;
            position++;
            _ = Take('+') || Take('-');
            Digits(leadingZeroAlone: false);
        }
        var written = json[start..position];
        return written.Length > MaxNumber
            ? throw Broken("Number length exceeds the maximum")
            : real && exactDecimals ? JsonTree.Of(new BigDecimal(written))
            : real ? JsonTree.Of(double.Parse(written, NumberStyles.Float, CultureInfo.InvariantCulture))
            : JsonTree.Of(BigInteger.Parse(written, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture));
    }

    private void Digits(bool leadingZeroAlone)
    {
        var start = position;
        while (position < json.Length && char.IsAsciiDigit(json[position]))
        {
            position++;
        }
        if (position == start || (leadingZeroAlone && json[start] == '0' && position - start > 1))
        {
            throw Broken("Invalid number");
        }
    }

    /// <summary>The characters of a string up to its closing quote (the opening one at the position), a lone surrogate escape kept as it is.</summary>
    private string Text(int limit)
    {
        position++;
        var text = new StringBuilder();
        while (true)
        {
            if (position >= json.Length)
            {
                throw Broken("Unexpected end-of-input in a string");
            }
            var character = json[position++];
            if (character == '"')
            {
                return text.ToString();
            }
            text.Append(character == '\\' ? Escape() : character < ' ' ? throw Broken("Illegal unquoted character") : character);
            if (text.Length > limit)
            {
                throw Broken("String length exceeds the maximum");
            }
        }
    }

    private char Escape()
    {
        if (position >= json.Length)
        {
            throw Broken("Unexpected end-of-input in a string");
        }
        var escaped = json[position++];
        return escaped switch
        {
            '"' or '\\' or '/' => escaped,
            'b' => '\b',
            'f' => '\f',
            'n' => '\n',
            'r' => '\r',
            't' => '\t',
            'u' => Unicode(),
            _ => throw Broken("Unrecognized character escape"),
        };
    }

    private char Unicode()
    {
        if (position + 4 > json.Length || !ushort.TryParse(json.AsSpan(position, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var code))
        {
            throw Broken("Unexpected character in a unicode escape");
        }
        position += 4;
        return (char)code;
    }

    private void Deeper(int depth)
    {
        if (depth > MaxDepth)
        {
            throw Broken("Document nesting depth exceeds the maximum of " + MaxDepth.ToString(CultureInfo.InvariantCulture));
        }
    }

    private void SkipSpace()
    {
        while (position < json.Length && IsSpace(json[position]))
        {
            position++;
        }
    }

    private static bool IsSpace(char character) => character is ' ' or '\t' or '\n' or '\r';

    private bool Take(char expected)
    {
        var found = position < json.Length && json[position] == expected;
        position += found ? 1 : 0;
        return found;
    }

    private void Expect(char expected)
    {
        if (!Take(expected))
        {
            throw Broken("Expected " + expected);
        }
    }

    private FormatException Broken(string reason) => new(reason + " at " + position.ToString(CultureInfo.InvariantCulture));
}
